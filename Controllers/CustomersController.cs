using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NorthwindWeb.Data;
using NorthwindWeb.Models;

namespace NorthwindWeb.Controllers
{
    public class CustomersController : Controller
    {
        private readonly NorthwindContext _context;

        public CustomersController(NorthwindContext context)
        {
            _context = context;
        }

        // GET: Customers
    public async Task<IActionResult> Index(int pagina = 1)
    {

        //var clientes = _context.Customers
        //.Where(c => c.Country == "Germany");

        //   var clientes = _context.Customers
        // .Where(c => c.CompanyName.StartsWith("A"));

        //   var clientes = _context.Customers
        // .Where(c => c.CompanyName.Contains("market"))

        //   var clientes = _context.Customers
        // .Where(c => c.Country == "Germany" || c.Country == "France")

        //   var clientes = _context.Customers
        // .Where(c => EF.Functions.ILike(c.CompanyName, "a%"))

        // var clientes = _context.Customers
        //     .Where(c => c.Country == "Germany")
        //     .OrderBy(c => c.CompanyName);

        // var clientes = _context.Customers
        //     .OrderBy(c => c.Country)
        //     .ThenBy(c => c.CompanyName);

        // var clientes = _context.Customers
        // .Where(c => EF.Functions.ILike(c.CompanyName, "a%"));

        //var clientes = _context.Customers
        //.OrderBy(c => c.CustomerId)
        //.Skip(10).Take(10);

        //----------------------Paginación Hardcodeada----------------------
        //int pagina =2;
        //int tamanio=10;

        //var clientes=_context.Customers
        //.OrderBy(c=>c.CustomerId)
        //.Skip((pagina-1)*tamanio).Take(tamanio);

        //Mostrar la 3era página con 8
        //int pagina =3;
        //int tamanio=8;

        //var clientes=_context.Customers
        //.OrderBy(c=>c.CustomerId)
        //.Skip((pagina-1)*tamanio).Take(tamanio);

        //ViewBag.Total=await _context.Customers.CountAsync();

        //ViewBag.TotalAlemanes=await _context.Customers.CountAsync(c => c.Country == "Germany");

        //-------------------Mostrar los clientes que pertenezcan a Germany o France, siempre que el nombre de su compañía comience con la letra A.
        //var clientes = _context.Customers
        //.Where(c => (c.Country == "Germany" || c.Country == "France") && c.CompanyName.StartsWith("A"));

        //-------------------Mostrar los primeros cinco clientes de France, de la página 1, ordenados descendentemente por nombre de compañía.
        /*var clientes = _context.Customers
        .Where(c => c.Country == "France")
        .OrderByDescending(c=>c.CompanyName)
        .Take(5);*/

        //-------------------Comprobar si existe al menos un cliente cuya región sea SP y cuantos de estos son
        /*var clienteSP = _context.Customers
        .Where(c => c.Country == "France")
        .OrderByDescending(c=>c.CompanyName)
        .Take(5);*/

        /*-------------------Mostrar los clientes que pertenezcan a Germany o France, cuyo nombre de compañía comience con la letra A.

Los resultados deberán ordenarse primero por país, por ciudad ascendence y después por nombre de compañía descendente, ambos alfabéticamente.

Presentar un máximo de 10 clientes.*/
        /*var clientes = _context.Customers
        .Where(c => (c.Country == "Germany" || c.Country == "France") && c.CompanyName.StartsWith("A"))
        .OrderBy(c=>c.Country)
        .ThenBy(c => c.City)
        .ThenByDescending(c => c.CompanyName)
        .Take(10);*/

        /*Mostrar las primeras 8 compañías cuyos nombres comiencen con A o B. Ordenar primero por país de la Z a la A y después por nombre de compañía de la A a la Z.*/
        /*var clientes = _context.Customers
        .Where(c => c.CompanyName.StartsWith("A") || c.CompanyName.StartsWith("B"))
        .OrderByDescending(c=>c.Country)
        .ThenBy(c => c.CompanyName)
        .Take(8);*/

        /*Mostrar los clientes de France o UK cuyo cargo de contacto contenga la palabra Manager. Ordenar primero por cargo de la A a la Z y después por compañía de la Z a la A.
        var clientes = _context.Customers
        .Where(c => (c.Country == "France" || c.Country == "UK") && EF.Functions.ILike(c.ContactTitle, "%Manager%"))
        .OrderBy(c=>c.ContactTitle)
        .ThenByDescending(c => c.CompanyName);*/

        /*Obtener los clientes de London. Ordenar primero por cargo de contacto de la Z a la A y después por nombre de compañía de la A a la Z.
        var clientes = _context.Customers
        .Where(c => c.City == "London")
        .OrderByDescending(c=>c.ContactTitle)
        .ThenBy(c => c.CompanyName);*/

        /*Una aplicación muestra 5 clientes por página. Obtener la segunda página de los clientes de Brazil, ordenando primero por ciudad de la A a la Z y después por compañía de la Z a la A.
        var clientes = _context.Customers
        .Where(c => c.Country == "Brazil")
        .OrderBy(c=>c.City)
        .ThenByDescending(c => c.CompanyName)
        .Skip(5).Take(5);*/
        var consulta = _context.Customers
            .OrderBy(c => c.CompanyName)
            .ThenBy(c => c.CustomerId);

        var total = await consulta.CountAsync();
        pagina = Paginacion.NormalizarPagina(pagina, total);
        var clientes = await consulta
            .Skip((pagina - 1) * Paginacion.TamanoPagina)
            .Take(Paginacion.TamanoPagina)
            .ToListAsync();

        Paginacion.Publicar(this, pagina, total);
        ViewBag.Total = await _context.Customers.CountAsync(c =>
            c.Country == "UK" && c.ContactTitle != null && EF.Functions.ILike(c.ContactTitle, "%Sales%"));
        ViewBag.TotalPaises = await _context.Customers
            .Select(c => c.Country)
            .Distinct()
            .CountAsync();

        var ranking = await _context.Customers
            .Join(_context.Orders,
                c => c.CustomerId,
                o => o.CustomerId,
                (c, o) => new { c.CompanyName, o.OrderId })
            .Join(_context.OrderDetails,
                co => co.OrderId,
                od => od.OrderId,
                (co, od) => new { co.CompanyName, od.Quantity })
            .GroupBy(x => x.CompanyName)
            .Select(g => new { Compania = g.Key, Unidades = g.Sum(x => (int)x.Quantity) })
            .OrderByDescending(x => x.Unidades)
            .ThenBy(x => x.Compania)
            .Take(5)
            .ToListAsync();
        ViewBag.RankingUnidades = ranking
            .Select(x => $"{x.Compania}: {x.Unidades} unidades")
            .ToList();

        return View(clientes);

    }

        // GET: Customers/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(m => m.CustomerId == id);
            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        // GET: Customers/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Customers/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("CustomerId,CompanyName,ContactName,ContactTitle,Address,City,Region,PostalCode,Country,Phone,Fax")] Customer customer)
        {
            if (ModelState.IsValid)
            {
                _context.Add(customer);
                if (await GuardarAsync("No se pudo crear el cliente. El código puede estar repetido o los datos no cumplen las restricciones."))
                {
                    return RedirectToAction(nameof(Index));
                }
            }
            return View(customer);
        }

        // GET: Customers/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
            {
                return NotFound();
            }
            return View(customer);
        }

        // POST: Customers/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("CustomerId,CompanyName,ContactName,ContactTitle,Address,City,Region,PostalCode,Country,Phone,Fax")] Customer customer)
        {
            if (id != customer.CustomerId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                _context.Update(customer);
                try
                {
                    if (await GuardarAsync("No se pudo actualizar el cliente."))
                    {
                        return RedirectToAction(nameof(Index));
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CustomerExists(customer.CustomerId))
                    {
                        return NotFound();
                    }

                    throw;
                }
            }
            return View(customer);
        }

        // GET: Customers/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(m => m.CustomerId == id);
            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        // POST: Customers/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer != null)
            {
                _context.Customers.Remove(customer);
            }

            if (!await GuardarAsync("No se puede eliminar el cliente porque tiene pedidos relacionados."))
            {
                TempData["ErrorReferencial"] = "No se puede eliminar el cliente porque tiene pedidos relacionados.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> GuardarAsync(string mensaje)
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
                ModelState.AddModelError(string.Empty, mensaje);
                return false;
            }
        }

        private bool CustomerExists(string id)
        {
            return _context.Customers.Any(e => e.CustomerId == id);
        }
    }
}
