using LaCalidad.Web.Data;
using LaCalidad.Web.Models;
using LaCalidad.Web.Models.Mongo;
using LaCalidad.Web.Services;
using LaCalidad.Web.Services.Mongo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LaCalidad.Web.Controllers;

[Authorize(Roles = "Administrador,BodegueroProduccion")]
public class ComprasController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IUserSessionService _session;
    private readonly IMongoPersistenciaService _mongo;

    public ComprasController(ApplicationDbContext context, IUserSessionService session, IMongoPersistenciaService mongo)
    {
        _context = context;
        _session = session;
        _mongo = mongo;
    }

    public async Task<IActionResult> Index(int page = 1)
    {
        const int pageSize = 10;
        page = page < 1 ? 1 : page;
        var sucursalId = await ObtenerSucursalActivaIdAsync();

        var query = _context.Compras
            .AsNoTracking()
            .Include(c => c.Proveedor)
            .Include(c => c.Sucursal)
            .Where(c => c.SucursalId == sucursalId);

        ViewBag.TotalAcumulado = await query.SumAsync(c => (decimal?)c.Total) ?? 0m;
        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var items = await query
            .OrderByDescending(c => c.FechaUtc)
            .ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.Total = total;
        return View(items);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();
        var compra = await _context.Compras
            .AsNoTracking()
            .Include(c => c.Proveedor)
            .Include(c => c.Sucursal)
            .Include(c => c.Detalles).ThenInclude(d => d.Producto)
            .FirstOrDefaultAsync(c => c.Id == id.Value);
        if (compra is null) return NotFound();
        return View(compra);
    }

    public async Task<IActionResult> Create()
    {
        await CargarCombos();
        var compra = new Compra
        {
            SucursalId = await ObtenerSucursalActivaIdAsync(),
            FechaUtc = DateTime.UtcNow,
            Detalles = new List<DetalleCompra> { new() { TipoBodegaDestino = TipoBodega.PorTratar, Cantidad = 1, CostoUnitario = 0 } }
        };
        return View(compra);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Compra compra)
    {
        compra.SucursalId = await ObtenerSucursalActivaIdAsync();
        compra.UsuarioEmail = User.Identity?.Name;
        compra.FechaUtc = DateTime.UtcNow;
        compra.Detalles = (compra.Detalles ?? new List<DetalleCompra>())
            .Where(d => d.ProductoId > 0 && d.Cantidad > 0)
            .ToList();

        if (!compra.Detalles.Any())
            ModelState.AddModelError(string.Empty, "Debe agregar al menos un detalle de compra.");

        foreach (var d in compra.Detalles)
        {
            d.Subtotal = Math.Round(d.Cantidad * d.CostoUnitario, 2);
        }
        compra.Total = compra.Detalles.Sum(d => d.Subtotal);

        if (!ModelState.IsValid)
        {
            await CargarCombos(compra.ProveedorId);
            if (!compra.Detalles.Any()) compra.Detalles.Add(new DetalleCompra { TipoBodegaDestino = TipoBodega.PorTratar, Cantidad = 1 });
            return View(compra);
        }

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            _context.Compras.Add(compra);
            await _context.SaveChangesAsync(); // genera Compra.Id y persiste detalles

            foreach (var d in compra.Detalles)
            {
                var inv = await _context.Inventarios.FirstOrDefaultAsync(i =>
                    i.SucursalId == compra.SucursalId && i.ProductoId == d.ProductoId && i.TipoBodega == d.TipoBodegaDestino);

                var stockAnterior = inv?.CantidadActual ?? 0m;
                if (inv is null)
                {
                    inv = new Inventario
                    {
                        SucursalId = compra.SucursalId,
                        ProductoId = d.ProductoId,
                        TipoBodega = d.TipoBodegaDestino,
                        CantidadActual = d.Cantidad,
                        UltimaActualizacionUtc = DateTime.UtcNow
                    };
                    _context.Inventarios.Add(inv);
                }
                else
                {
                    inv.CantidadActual += d.Cantidad;
                    inv.UltimaActualizacionUtc = DateTime.UtcNow;
                }

                _context.MovimientosInventario.Add(new MovimientoInventario
                {
                    SucursalId = compra.SucursalId,
                    ProductoId = d.ProductoId,
                    TipoBodega = d.TipoBodegaDestino,
                    TipoMovimiento = "Entrada",
                    Cantidad = d.Cantidad,
                    StockAnterior = stockAnterior,
                    StockNuevo = stockAnterior + d.Cantidad,
                    Referencia = $"Compra #{compra.Id}",
                    UsuarioEmail = compra.UsuarioEmail,
                    FechaUtc = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            await _mongo.RegistrarLogAsync(new LogAuditoriaDoc
            {
                Entidad = "Compra",
                EntidadId = compra.Id,
                Accion = "Crear",
                SucursalId = compra.SucursalId,
                UsuarioEmail = compra.UsuarioEmail,
                FechaUtc = DateTime.UtcNow,
                Resumen = $"Compra #{compra.Id} registrada. Total {compra.Total:N2}.",
                Metadatos = new Dictionary<string, string>
                {
                    ["ProveedorId"] = compra.ProveedorId.ToString(),
                    ["NumeroComprobante"] = compra.NumeroComprobante ?? string.Empty,
                    ["CantidadDetalles"] = compra.Detalles.Count.ToString()
                }
            });

            TempData["Success"] = $"Compra #{compra.Id} registrada correctamente.";
            return RedirectToAction(nameof(Index));
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private async Task CargarCombos(int? proveedorId = null)
    {
        ViewBag.Proveedores = new SelectList(await _context.Proveedores.Where(p => p.Activo).OrderBy(p => p.Nombre).ToListAsync(), "Id", "Nombre", proveedorId);
        ViewBag.Productos = await _context.Productos.Where(p => p.Activo).OrderBy(p => p.Nombre)
            .Select(p => new { p.Id, Nombre = p.Codigo + " - " + p.Nombre + " (" + p.UnidadMedida + ")" }).ToListAsync();
    }

    private async Task<int> ObtenerSucursalActivaIdAsync()
    {
        var id = _session.GetSucursalActivaId();
        if (id.HasValue && await _context.Sucursales.AnyAsync(s => s.Id == id.Value && s.Activa))
            return id.Value;
        var primera = await _context.Sucursales.Where(s => s.Activa).OrderBy(s => s.Id).Select(s => s.Id).FirstOrDefaultAsync();
        if (primera == 0) throw new InvalidOperationException("No existe una sucursal activa.");
        _session.SetSucursalActivaId(primera);
        return primera;
    }
}
