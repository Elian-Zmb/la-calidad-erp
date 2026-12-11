using System.Diagnostics;
using LaCalidad.Web.Data;
using LaCalidad.Web.Models;
using LaCalidad.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LaCalidad.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IUserSessionService _session;

    public HomeController(ApplicationDbContext context, IUserSessionService session)
    {
        _context = context;
        _session = session;
    }

    public async Task<IActionResult> Index()
    {
        var hoyUtc = DateTime.UtcNow.Date;
        var mananaUtc = hoyUtc.AddDays(1);

        var totalProductos = await _context.Productos.AsNoTracking().CountAsync();
        var ventasHoy = await _context.Ventas.AsNoTracking()
            .Where(v => v.FechaUtc >= hoyUtc && v.FechaUtc < mananaUtc)
            .SumAsync(v => (decimal?)v.Total) ?? 0m;
        var ticketsHoy = await _context.Ventas.AsNoTracking()
            .CountAsync(v => v.FechaUtc >= hoyUtc && v.FechaUtc < mananaUtc);

        var alertasStockBajo = await _context.Inventarios.AsNoTracking()
            .Include(i => i.Producto)
            .CountAsync(i => i.Producto != null && i.CantidadActual <= i.Producto.StockMinimo);

        var ultimaVentaId = _session.GetUltimaVentaId();
        Venta? ultimaVenta = null;
        if (ultimaVentaId.HasValue)
        {
            ultimaVenta = await _context.Ventas.AsNoTracking()
                .Include(v => v.Cliente)
                .FirstOrDefaultAsync(v => v.Id == ultimaVentaId.Value);
        }

        ViewBag.TotalProductos = totalProductos;
        ViewBag.VentasHoy = ventasHoy;
        ViewBag.TicketsHoy = ticketsHoy;
        ViewBag.AlertasStockBajo = alertasStockBajo;
        ViewBag.UltimaVenta = ultimaVenta;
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
