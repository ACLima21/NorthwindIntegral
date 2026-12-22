using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindWeb.Data;
using NorthwindWeb.Models;
using NorthwindWeb.Services;

namespace NorthwindWeb.Controllers
{
    public class OrdersController : Controller
    {
        private readonly NorthwindContext _context;
        private readonly IOrderNotificationService _orderNotification;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(
            NorthwindContext context,
            IOrderNotificationService orderNotification,
            ILogger<OrdersController> logger)
        {
            _context = context;
            _orderNotification = orderNotification;
            _logger = logger;
        }

        // GET: Orders
        public async Task<IActionResult> Index(int pagina = 1)
        {
            var consulta = _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Employee)
                .Include(o => o.ShipViaNavigation)
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.OrderId);

            var total = await consulta.CountAsync();
            pagina = Paginacion.NormalizarPagina(pagina, total);
            var pedidos = await consulta
                .Skip((pagina - 1) * Paginacion.TamanoPagina)
                .Take(Paginacion.TamanoPagina)
                .ToListAsync();

            Paginacion.Publicar(this, pagina, total);
            ViewBag.TotalPedidos = total;
            ViewBag.PedidosSinEnviar = await _context.Orders.CountAsync(o => o.ShippedDate == null);
            ViewBag.FletePromedio = await _context.Orders.AverageAsync(o => (decimal?)o.Freight) ?? 0m;

            var reporte = await _context.Orders
                .Join(_context.OrderDetails,
                    o => o.OrderId,
                    d => d.OrderId,
                    (o, d) => new { d.ProductId, d.Quantity, d.UnitPrice, d.Discount })
                .Join(_context.Products,
                    x => x.ProductId,
                    p => p.ProductId,
                    (x, p) => new
                    {
                        p.CategoryId,
                        p.SupplierId,
                        x.Quantity,
                        x.UnitPrice,
                        x.Discount
                    })
                .Join(_context.Categories,
                    x => x.CategoryId!.Value,
                    cat => cat.CategoryId,
                    (x, cat) => new
                    {
                        cat.CategoryName,
                        x.SupplierId,
                        x.Quantity,
                        x.UnitPrice,
                        x.Discount
                    })
                .Join(_context.Suppliers,
                    x => x.SupplierId!.Value,
                    s => s.SupplierId,
                    (x, s) => new
                    {
                        x.CategoryName,
                        Proveedor = s.CompanyName,
                        x.Quantity,
                        Importe = x.Quantity * x.UnitPrice * (1 - x.Discount)
                    })
                .GroupBy(x => new { x.CategoryName, x.Proveedor })
                .Select(g => new
                {
                    g.Key.CategoryName,
                    g.Key.Proveedor,
                    Unidades = g.Sum(x => (int)x.Quantity),
                    Importe = g.Sum(x => x.Importe)
                })
                .OrderByDescending(x => x.Unidades)
                .ThenBy(x => x.CategoryName)
                .ThenBy(x => x.Proveedor)
                .Take(5)
                .ToListAsync();

            ViewBag.Reporte = reporte
                .Select(x => $"{x.CategoryName} — {x.Proveedor}: {x.Unidades} u. — {x.Importe:F2}")
                .ToList();

            return View(pedidos);
        }
        public async Task<IActionResult> IndexTest()
        {

            var resultado=await _context.OrderDetails
            /*Relacionar OrderDetails y Products. Mostrar las ocho líneas de pedido con mayor cantidad de unidades, indicando pedido, nombre de producto, cantidad y precio unitario de la línea. Ordenar por cantidad descendente y pedido ascendente.*/
            .Join(_context.Products,
                d => d.ProductId,
                p => p.ProductId,
                (d, p) => new
                {
                    d.OrderId,
                    p.ProductName,
                    d.Quantity,
                    d.UnitPrice
                })
            .OrderByDescending(x => x.Quantity)
            .ThenBy(x => x.OrderId)
            .Take(8)
            .ToListAsync();
            
            ViewBag.Reporte = resultado
            .Select(x => $"Pedido {x.OrderId} — {x.ProductName} — {x.Quantity} u. — {x.UnitPrice:F2}")
            .ToList();

            var northwindContext = _context.Orders.Include(o => o.Customer).Include(o => o.Employee).Include(o => o.ShipViaNavigation);
            return View(await northwindContext.ToListAsync());

            
        }

        // GET: Orders/Details/5
        public async Task<IActionResult> Details(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Employee)
                .Include(o => o.ShipViaNavigation)
                .FirstOrDefaultAsync(m => m.OrderId == id);
            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // GET: Orders/Create
        public IActionResult Create()
        {
            ViewData["CustomerId"] = new SelectList(_context.Customers, "CustomerId", "CompanyName");
            ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "LastName");
            ViewData["ShipVia"] = new SelectList(_context.Shippers, "ShipperId", "CompanyName");
            return View();
        }

        // POST: Orders/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("OrderId,CustomerId,EmployeeId,OrderDate,RequiredDate,ShippedDate,ShipVia,Freight,ShipName,ShipAddress,ShipCity,ShipRegion,ShipPostalCode,ShipCountry")] Order order)
        {
            if (ModelState.IsValid)
            {
                _context.Add(order);
                if (!await GuardarAsync())
                {
                    ViewData["CustomerId"] = new SelectList(_context.Customers, "CustomerId", "CompanyName", order.CustomerId);
                    ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "LastName", order.EmployeeId);
                    ViewData["ShipVia"] = new SelectList(_context.Shippers, "ShipperId", "CompanyName", order.ShipVia);
                    return View(order);
                }

                // El INSERT ya fue confirmado. Un fallo posterior no revierte el pedido.
                try
                {
                    await _context.Entry(order).Reference(o => o.Customer).LoadAsync();
                    await _context.Entry(order).Collection(o => o.OrderDetails)
                        .Query()
                        .Include(d => d.Product)
                        .LoadAsync();

                    var aceptado = await _orderNotification.SendOrderCreatedAsync(order);
                    if (aceptado)
                    {
                        TempData["NotificationInfo"] = "Pedido registrado. El servidor SMTP aceptó el aviso.";
                    }
                    else
                    {
                        TempData["NotificationWarning"] = "Pedido registrado, pero no hay destinatario en Email:NotificationTo.";
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "No se pudo enviar la notificación del pedido {OrderId}.", order.OrderId);
                    TempData["NotificationWarning"] = "Pedido registrado, pero no se pudo enviar la notificación por correo.";
                }

                return RedirectToAction(nameof(Index));
            }
            ViewData["CustomerId"] = new SelectList(_context.Customers, "CustomerId", "CompanyName", order.CustomerId);
            ViewData["EmployeeId"] = new SelectList(_context.Employees,"EmployeeId", "LastName", order.EmployeeId);
            ViewData["ShipVia"] = new SelectList(_context.Shippers, "ShipperId", "CompanyName", order.ShipVia);
            return View(order);
        }

        // GET: Orders/Edit/5
        public async Task<IActionResult> Edit(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }
            ViewData["CustomerId"] = new SelectList(_context.Customers, "CustomerId", "CompanyName", order.CustomerId);
            ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "LastName", order.EmployeeId);
            ViewData["ShipVia"] = new SelectList(_context.Shippers, "ShipperId", "CompanyName", order.ShipVia);
            return View(order);
        }

        // POST: Orders/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(short id, [Bind("OrderId,CustomerId,EmployeeId,OrderDate,RequiredDate,ShippedDate,ShipVia,Freight,ShipName,ShipAddress,ShipCity,ShipRegion,ShipPostalCode,ShipCountry")] Order order)
        {
            if (id != order.OrderId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                _context.Update(order);
                try
                {
                    if (await GuardarAsync())
                    {
                        return RedirectToAction(nameof(Index));
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!OrderExists(order.OrderId))
                    {
                        return NotFound();
                    }

                    throw;
                }
            }
            ViewData["CustomerId"] = new SelectList(_context.Customers, "CustomerId", "CompanyName", order.CustomerId);
            ViewData["EmployeeId"] = new SelectList(_context.Employees, "EmployeeId", "LastName", order.EmployeeId);
            ViewData["ShipVia"] = new SelectList(_context.Shippers, "ShipperId", "CompanyName", order.ShipVia);
            return View(order);
        }

        // GET: Orders/Delete/5
        public async Task<IActionResult> Delete(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Employee)
                .Include(o => o.ShipViaNavigation)
                .FirstOrDefaultAsync(m => m.OrderId == id);
            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // POST: Orders/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(short id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order != null)
            {
                _context.Orders.Remove(order);
            }

            if (!await GuardarAsync())
            {
                TempData["ErrorReferencial"] = "No se puede eliminar el pedido porque tiene líneas de detalle relacionadas.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> GuardarAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                throw;
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty, "No se pudo guardar el pedido. Revise cliente, empleado y transportista.");
                return false;
            }
        }

        private bool OrderExists(short id)
        {
            return _context.Orders.Any(e => e.OrderId == id);
        }
    }
}
