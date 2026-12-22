using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NorthwindWeb.Data;
using NorthwindWeb.Models;

namespace NorthwindWeb.Controllers;

public class HomeController : Controller
{
    private readonly NorthwindContext _context;

    public HomeController(NorthwindContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Productos = await _context.Products.CountAsync();
        ViewBag.Clientes = await _context.Customers.CountAsync();
        ViewBag.Pedidos = await _context.Orders.CountAsync();
        ViewBag.Empleados = await _context.Employees.CountAsync();
        ViewBag.StockBajo = await _context.Products.CountAsync(p =>
            p.UnitsInStock != null && p.ReorderLevel != null && p.UnitsInStock <= p.ReorderLevel);
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
