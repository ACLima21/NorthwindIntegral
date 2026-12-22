using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindWeb.Data;
using NorthwindWeb.Models;
using NorthwindWeb.Security;

namespace NorthwindWeb.Controllers
{
    public class ProductsController : Controller
    {
        private readonly NorthwindContext _context;

        public ProductsController(NorthwindContext context)
        {
            _context = context;
        }

        // GET: Products
        public async Task<IActionResult> Index(int pagina = 1)
        {
            var consulta = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Supplier)
                .OrderBy(p => p.ProductName)
                .ThenBy(p => p.ProductId);

            var total = await consulta.CountAsync();
            pagina = Paginacion.NormalizarPagina(pagina, total);
            var productos = await consulta
                .Skip((pagina - 1) * Paginacion.TamanoPagina)
                .Take(Paginacion.TamanoPagina)
                .ToListAsync();

            Paginacion.Publicar(this, pagina, total);
            ViewBag.TotalProductos = total;
            ViewBag.ConStock = await _context.Products.CountAsync(p => p.UnitsInStock > 0);
            ViewBag.PrecioMayor30 = await _context.Products.CountAsync(p => p.UnitPrice > 30);

            var topProveedores = await _context.Products
                .Where(p => p.Supplier != null)
                .GroupBy(p => p.Supplier!.CompanyName)
                .Select(g => new { Proveedor = g.Key, Cantidad = g.Count() })
                .OrderByDescending(x => x.Cantidad)
                .ThenBy(x => x.Proveedor)
                .Take(5)
                .ToListAsync();
            ViewBag.TopProveedores = topProveedores
                .Select(x => $"{x.Proveedor}: {x.Cantidad} productos")
                .ToList();

            var reporte = await _context.Products
                .Join(_context.Categories,
                    p => p.CategoryId,
                    c => c.CategoryId,
                    (p, c) => new { p, c.CategoryName })
                .Join(_context.Suppliers,
                    pc => pc.p.SupplierId,
                    s => s.SupplierId,
                    (pc, s) => new
                    {
                        pc.p.ProductName,
                        pc.CategoryName,
                        s.CompanyName,
                        s.Country,
                        pc.p.UnitPrice
                    })
                .Where(x => x.CategoryName == "Seafood")
                .OrderBy(x => x.Country)
                .ThenByDescending(x => x.CompanyName)
                .ThenByDescending(x => x.UnitPrice)
                .Take(7)
                .ToListAsync();

            ViewBag.Reporte = reporte
                .Select(x => $"{x.ProductName} — {x.CategoryName} — {x.CompanyName} — {x.Country} — {x.UnitPrice:F2}")
                .ToList();

            return View(productos);
        }
        public async Task<IActionResult> IndexTest()
        {
            /*var northwindContext = _context.Products
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Where(p=>p.UnitsInStock>0)
            .OrderByDescending(p=>p.UnitPrice)
            .ThenBy(p=>p.ProductName)
            .Take(10);*/

            var resultado=await _context.Products
            .Join(_context.Categories,
                p=>p.CategoryId,
                c=>c.CategoryId,
                    (p,c)=> new
                    {
                        p.ProductName,
                        c.CategoryName
                    })
            .OrderByDescending(pc=>pc.ProductName)
            .Take(5)
            .ToListAsync()
            ;

            ViewBag.ResultadoJoin = resultado
            .Select(x => $"{x.ProductName} — {x.CategoryName}")

            .ToList();

            var northwindContext = _context.Products
            .Include(p=>p.Supplier)
            .Include(p=>p.Category)
            /*
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Where(p=>p.Category != null
                && p.Category.CategoryName=="Beverages")
            .OrderByDescending(p=>p.UnitPrice)
            .ThenBy(p=>p.ProductName)*/
            
            /*Mostrar los seis productos de mayor precio que tengan más de cero unidades en stock y cuyo precio sea superior a 30. Ordenar por precio descendente y, cuando haya empate, por nombre de producto ascendente.
            .Where(p=>p.UnitsInStock>0 && p.UnitPrice>30)
            .OrderByDescending(p=>p.UnitPrice)
            .ThenBy(p=>p.ProductName)
            .Take(6)*/

            /*Mostrar productos de proveedores de Canada con stock mayor que cero, ordenando por región del proveedor ascendente, ciudad descendente y nombre del producto ascendente.
            .Include(p=>p.Supplier)
            .Where(p=> p.Supplier!.Country == "Canada" && p.UnitsInStock > 0)
            .OrderBy(p=> p.Supplier!.Region)
            .ThenByDescending(p=>p.Supplier!.City)
            .ThenBy(p=>p.ProductName)*/

            /*Mostrar productos cuyos proveedores contengan «Trading» en su nombre de compañía y cuyo precio sea superior a 10. Ordenar primero por proveedor descendente, después por categoría ascendente y finalmente por precio descendente.
            .Include(p=>p.Supplier)
            .Include(p=>p.Category)
            .Where(p=> EF.Functions.ILike(p.Supplier!.CompanyName, "%Trading%") && p.UnitPrice>10)
            .OrderByDescending(p=>p.Supplier!.CompanyName)
            .ThenBy(p=>p.Category!.CategoryName)
            .ThenByDescending(p=>p.UnitPrice)*/

            /*Mostrar la tercera página de productos cuyos proveedores pertenecen a USA. Utilizar tres registros por página y ordenar por ciudad del proveedor ascendente, producto descendente e identificador ascendente.
            .Where(p=>p.Supplier!.Country == "USA")
            .OrderBy(p=>p.Supplier!.City)
            .ThenByDescending(p=>p.ProductName)
            .ThenBy(p=>p.ProductId)
            .Skip(6)
            .Take(3)*/

            /*Mostrar los 4 primeros productos cuya presentación (QuantityPerUnit) contenga boxes, sin distinguir mayúsculas y minúsculas, cuyo precio sea igual o inferior a 30 y que tengan stock. Ordenar primero por categoría ascendente y luego por precio descendente.
            .Where(p=> EF.Functions.ILike(p.QuantityPerUnit!, "%boxes%") && p.UnitPrice<=30 && p.UnitsInStock > 0)
            .OrderBy(p=>p.Category!.CategoryId)
            .ThenByDescending(p=>p.UnitPrice)
            .Take(4)*/

            /*14. Buscar productos cuya descripción de categoría contenga fish o sweet, sin distinguir mayúsculas y minúsculas, y cuyo precio sea igual o inferior a 30. Ordenar por categoría ascendente, precio ascendente e identificador ascendente. Omitir los tres primeros y recuperar los tres siguientes.*/
            .Where(p=> ( EF.Functions.ILike(p.Category!.Description!, "%fish%") || EF.Functions.ILike(p.Category!.Description!, "%sweet%") ) && p.UnitPrice<=30)
            .OrderBy(p=>p.Category!.CategoryName)
            .ThenBy(p=>p.UnitPrice)
            .ThenBy(p=>p.ProductId)
            .Skip(3)
            .Take(3)
            ;

            return View(await northwindContext.ToListAsync());
        }

        // GET: Products/Details/5
        public async Task<IActionResult> Details(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Supplier)
                .FirstOrDefaultAsync(m => m.ProductId == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET: Products/Create
        [Authorize(Roles = RolesName.AdministradorOVendedor)]
        public IActionResult Create()
        {
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName");
            ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName");
            return View();
        }

        // POST: Products/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RolesName.AdministradorOVendedor)]
        public async Task<IActionResult> Create([Bind("ProductId,ProductName,SupplierId,CategoryId,QuantityPerUnit,UnitPrice,UnitsInStock,UnitsOnOrder,ReorderLevel,Discontinued")] Product product)
        {
            if (ModelState.IsValid)
            {
                _context.Add(product);
                if (await GuardarAsync())
                {
                    return RedirectToAction(nameof(Index));
                }
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName", product.CategoryId);
            ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName", product.SupplierId);
            return View(product);
        }

        // GET: Products/Edit/5
        [Authorize(Roles = RolesName.AdministradorOVendedor)]
        public async Task<IActionResult> Edit(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName", product.CategoryId);
            ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName", product.SupplierId);
            return View(product);
        }

        // POST: Products/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RolesName.AdministradorOVendedor)]
        public async Task<IActionResult> Edit(short id, [Bind("ProductId,ProductName,SupplierId,CategoryId,QuantityPerUnit,UnitPrice,UnitsInStock,UnitsOnOrder,ReorderLevel,Discontinued")] Product product)
        {
            if (id != product.ProductId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                _context.Update(product);
                try
                {
                    if (await GuardarAsync())
                    {
                        return RedirectToAction(nameof(Index));
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.ProductId))
                    {
                        return NotFound();
                    }

                    throw;
                }
            }
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName", product.CategoryId);
            ViewData["SupplierId"] = new SelectList(_context.Suppliers, "SupplierId", "CompanyName", product.SupplierId);
            return View(product);
        }

        // GET: Products/Delete/5
        [Authorize(Roles = RolesName.Administrador)]
        public async Task<IActionResult> Delete(short? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Supplier)
                .FirstOrDefaultAsync(m => m.ProductId == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST: Products/Delete/5
        [Authorize(Roles = RolesName.Administrador)]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(short id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
            }

            if (!await GuardarAsync())
            {
                TempData["ErrorReferencial"] = "No se puede eliminar el producto porque tiene líneas de pedido relacionadas.";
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
                ModelState.AddModelError(string.Empty, "No se pudo guardar el producto. Revise el proveedor, la categoría y los datos obligatorios.");
                return false;
            }
        }

        private bool ProductExists(short id)
        {
            return _context.Products.Any(e => e.ProductId == id);
        }
    }
}
