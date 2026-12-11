using LaCalidad.Web.Data;
using LaCalidad.Web.Models;
using LaCalidad.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LaCalidad.Web.Controllers;

[Authorize(Roles = "Administrador,BodegueroProduccion,CajeroVendedor")]
public class InventarioController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IUserSessionService _session;

    public InventarioController(ApplicationDbContext context, IUserSessionService session)
    {
        _context = context;
        _session = session;
    }

    public async Task<IActionResult> Index(TipoBodega? tipoBodega, string? q)
    {
        var sucursalId = await ObtenerSucursalActivaIdAsync();
        var query = _context.Inventarios
            .AsNoTracking()
            .Include(i => i.Producto)
            .Include(i => i.Sucursal)
            .Where(i => i.SucursalId == sucursalId);

        if (tipoBodega.HasValue)
        {
            query = query.Where(i => i.TipoBodega == tipoBodega.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(i => i.Producto != null && (EF.Functions.ILike(i.Producto.Nombre, term) || EF.Functions.ILike(i.Producto.Codigo, term)));
        }

        var items = await query
            .OrderBy(i => i.TipoBodega)
            .ThenBy(i => i.Producto!.Nombre)
            .ToListAsync();

        ViewBag.SucursalId = sucursalId;
        ViewBag.Sucursales = new SelectList(await _context.Sucursales.Where(s => s.Activa).OrderBy(s => s.Nombre).ToListAsync(), "Id", "Nombre", sucursalId);
        ViewBag.TipoBodega = tipoBodega;
        ViewBag.Query = q;
        ViewBag.TotalRegistros = items.Count;
        ViewBag.TotalUnidades = items.Sum(i => i.CantidadActual);
        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SeleccionarSucursal(int sucursalId, string? returnUrl = null)
    {
        _session.SetSucursalActivaId(sucursalId);
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Kardex(int? productoId, DateTime? desde, DateTime? hasta, int page = 1)
    {
        const int pageSize = 15;
        page = page < 1 ? 1 : page;
        var sucursalId = await ObtenerSucursalActivaIdAsync();

        // Join explícito con Producto y Sucursal
        var query =
            from m in _context.MovimientosInventario.AsNoTracking()
            join p in _context.Productos.AsNoTracking() on m.ProductoId equals p.Id
            join s in _context.Sucursales.AsNoTracking() on m.SucursalId equals s.Id
            where m.SucursalId == sucursalId
            select new KardexItemVm
            {
                FechaUtc = m.FechaUtc,
                Sucursal = s.Nombre,
                Producto = p.Nombre,
                Codigo = p.Codigo,
                TipoBodega = m.TipoBodega,
                TipoMovimiento = m.TipoMovimiento,
                Cantidad = m.Cantidad,
                StockAnterior = m.StockAnterior,
                StockNuevo = m.StockNuevo,
                Referencia = m.Referencia,
                UsuarioEmail = m.UsuarioEmail,
                ProductoId = p.Id
            };

        if (productoId.HasValue)
        {
            query = query.Where(x => x.ProductoId == productoId.Value);
        }
        if (desde.HasValue)
        {
            var d = DateTime.SpecifyKind(desde.Value.Date, DateTimeKind.Utc);
            query = query.Where(x => x.FechaUtc >= d);
        }
        if (hasta.HasValue)
        {
            var h = DateTime.SpecifyKind(hasta.Value.Date.AddDays(1), DateTimeKind.Utc);
            query = query.Where(x => x.FechaUtc < h);
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var items = await query
            .OrderByDescending(x => x.FechaUtc)
            .ThenByDescending(x => x.Producto)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.SucursalId = sucursalId;
        ViewBag.Sucursales = new SelectList(await _context.Sucursales.Where(s => s.Activa).OrderBy(s => s.Nombre).ToListAsync(), "Id", "Nombre", sucursalId);
        ViewBag.Productos = new SelectList(await _context.Productos.OrderBy(p => p.Nombre).ToListAsync(), "Id", "Nombre", productoId);
        ViewBag.ProductoId = productoId;
        ViewBag.Desde = desde?.ToString("yyyy-MM-dd");
        ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd");
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.Total = total;
        return View(items);
    }

    private async Task<int> ObtenerSucursalActivaIdAsync()
    {
        var id = _session.GetSucursalActivaId();
        if (id.HasValue && await _context.Sucursales.AnyAsync(s => s.Id == id.Value && s.Activa))
            return id.Value;

        var primera = await _context.Sucursales.Where(s => s.Activa).OrderBy(s => s.Id).Select(s => s.Id).FirstOrDefaultAsync();
        if (primera == 0)
            throw new InvalidOperationException("No existe una sucursal activa. Ejecute el seed de dominio.");

        _session.SetSucursalActivaId(primera);
        return primera;
    }
}

public class KardexItemVm
{
    public DateTime FechaUtc { get; set; }
    public string Sucursal { get; set; } = string.Empty;
    public string Producto { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public TipoBodega TipoBodega { get; set; }
    public string TipoMovimiento { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public decimal StockAnterior { get; set; }
    public decimal StockNuevo { get; set; }
    public string? Referencia { get; set; }
    public string? UsuarioEmail { get; set; }
    public int ProductoId { get; set; }
}
