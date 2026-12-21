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
    public async Task<IActionResult> Index()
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
        var clientes = _context.Customers
        /*Mostrar los primeros 5 clientes de UK, ordenados primero por ciudad de la A a la Z y después por compañía de la Z a la A. Incorporar mediante ViewBag un indicador que determine si existe al menos un cliente de UK cuyo cargo de contacto contenga la palabra Sales.
        
        .Where(c => c.Country == "UK")
        .OrderBy(c=>c.City)
        .ThenByDescending(c => c.CompanyName)
        .Take(5)*/

        /*Relacionar Customers, Orders y OrderDetails para identificar los cinco clientes que compraron la mayor cantidad total de unidades. Mostrar compañía y suma de unidades, ordenadas de mayor a menor.
        .Join(_context.Orders, 
            c => c.CustomerId, 
            o => o.CustomerId, 
                (c, o) => new { c, o })
        .Join(_context.OrderDetails,
            co => co.o.OrderId,
            od => od.OrderId,
                (co, od) => new { co.c, od })
        
        .Take(5)*/

        /*17. Mostrar los 5 primeros clientes cuyo nombre de contacto contenga la letra a y cuya ciudad comience con S o L, sin distinguir mayúsculas y minúsculas. Ordenar primero por país ascendente, después por ciudad descendente y finalmente por compañía ascendente.
        .Where(p=> EF.Functions.ILike(p.ContactName!,"%a%") && (EF.Functions.ILike(p.City!,"S%") || EF.Functions.ILike(p.City!,"L%")))
        .OrderBy(p=>p.Country)
        .ThenByDescending(p=>p.City)
        .ThenBy(p=>p.CompanyName)
        .Take(5);*/

        /*2. Mostrar clientes cuyo nombre de compañía termine con s o o, sin distinguir mayúsculas y minúsculas. Ordenar por país descendente, ciudad ascendente y nombre de compañía descendente. Omitir el primer registro y recuperar los tres siguientes.
        .Where(c=>EF.Functions.ILike(c.CompanyName,"%s") || EF.Functions.ILike(c.CompanyName,"%o"))
        .OrderByDescending(c=>c.Country)
        .ThenBy(c=>c.City)
        .ThenByDescending(c=>c.CompanyName)
        .Skip(1)
        .Take(3)*/

        /*19. Obtener clientes cuyo cargo de contacto contenga Sales, cuyo nombre de compañía contenga la letra a y que no pertenezcan a Germany. Las búsquedas de texto deben ignorar mayúsculas y minúsculas. Ordenar por nombre del contacto descendente y compañía ascendente. Omitir los dos primeros y mostrar los tres siguientes.*/
        .Where(p=> EF.Functions.ILike(p.ContactName!,"%Sales%") && EF.Functions.ILike(p.CompanyName!,"%a%") && p.Country!="Germany")
        .OrderByDescending(p=>p.ContactName)
        .ThenBy(p=>p.CompanyName)
        .Skip(2)
        .Take(3)
        ;

        ViewBag.Total=await _context.Customers.CountAsync(c => c.Country == "UK" && EF.Functions.ILike(c.ContactTitle!, "%Sales%"));

        //return View(await clientes.ToListAsync());
        //return View(await _context.Customers.ToListAsync());
        return View(await clientes.ToListAsync());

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
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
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
                try
                {
                    _context.Update(customer);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CustomerExists(customer.CustomerId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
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

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CustomerExists(string id)
        {
            return _context.Customers.Any(e => e.CustomerId == id);
        }
    }
}
