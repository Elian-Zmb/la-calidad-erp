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
public class DespostesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IUserSessionService _session;
    private readonly IMongoPersistenciaService _mongo;

    public DespostesController(ApplicationDbContext context, IUserSessionService session, IMongoPersistenciaService mongo)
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

        var query = _context.Despostes
            .AsNoTracking()
            .Include(d => d.Sucursal)
            .Include(d => d.ProductoOrigen)
            .Where(d => d.SucursalId == sucursalId);

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var items = await query
            .OrderByDescending(d => d.FechaUtc)
            .ThenByDescending(d => d.Id)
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
        var desposte = await _context.Despostes
            .AsNoTracking()
            .Include(d => d.Sucursal)
            .Include(d => d.ProductoOrigen)
            .Include(d => d.Detalles).ThenInclude(x => x.ProductoDestino)
            .FirstOrDefaultAsync(d => d.Id == id.Value);
        if (desposte is null) return NotFound();
        return View(desposte);
    }

    public async Task<IActionResult> Create()
    {
        await CargarCombos();
        var model = new Desposte
        {
            SucursalId = await ObtenerSucursalActivaIdAsync(),
            FechaUtc = DateTime.UtcNow,
            Detalles = new List<DetalleDesposte> { new() { TipoBodegaDestino = TipoBodega.Venta, PesoObtenido = 0 } }
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Desposte desposte)
    {
        desposte.SucursalId = await ObtenerSucursalActivaIdAsync();
        desposte.UsuarioEmail = User.Identity?.Name;
        desposte.FechaUtc = DateTime.UtcNow;
        desposte.Detalles = (desposte.Detalles ?? new List<DetalleDesposte>())
            .Where(d => d.ProductoDestinoId > 0 && d.PesoObtenido > 0)
            .ToList();

        if (!desposte.Detalles.Any())
            ModelState.AddModelError(string.Empty, "Debe agregar al menos un detalle de desposte.");

        if (desposte.Detalles.Any(d => d.TipoBodegaDestino != TipoBodega.Venta && d.TipoBodegaDestino != TipoBodega.Produccion))
            ModelState.AddModelError(string.Empty, "Los cortes solo pueden ir a bodega Venta o Producción.");

        var sumaObtenida = desposte.Detalles.Sum(d => d.PesoObtenido);
        if (sumaObtenida > desposte.PesoOrigen)
            ModelState.AddModelError(string.Empty, "La suma de pesos obtenidos no puede ser mayor al peso origen.");

        desposte.PesoMerma = desposte.PesoOrigen - sumaObtenida;

        var invOrigen = await _context.Inventarios.FirstOrDefaultAsync(i =>
            i.SucursalId == desposte.SucursalId && i.ProductoId == desposte.ProductoOrigenId && i.TipoBodega == TipoBodega.PorTratar);
        var stockOrigen = invOrigen?.CantidadActual ?? 0m;
        if (desposte.PesoOrigen <= 0)
            ModelState.AddModelError(nameof(Desposte.PesoOrigen), "El peso origen debe ser mayor a cero.");
        else if (stockOrigen < desposte.PesoOrigen)
            ModelState.AddModelError(nameof(Desposte.PesoOrigen), $"Stock insuficiente en PorTratar. Disponible: {stockOrigen:N3}.");

        if (!ModelState.IsValid)
        {
            await CargarCombos(desposte.ProductoOrigenId);
            if (!desposte.Detalles.Any()) desposte.Detalles.Add(new DetalleDesposte { TipoBodegaDestino = TipoBodega.Venta });
            return View(desposte);
        }

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            _context.Despostes.Add(desposte);
            await _context.SaveChangesAsync(); // genera Desposte.Id y persiste detalles

            // Descontar origen (PorTratar)
            var invOrigenDb = await _context.Inventarios.FirstAsync(i => i.Id == invOrigen!.Id);
            var anteriorOrigen = invOrigenDb.CantidadActual;
            invOrigenDb.CantidadActual -= desposte.PesoOrigen;
            invOrigenDb.UltimaActualizacionUtc = DateTime.UtcNow;
            _context.MovimientosInventario.Add(new MovimientoInventario
            {
                SucursalId = desposte.SucursalId,
                ProductoId = desposte.ProductoOrigenId,
                TipoBodega = TipoBodega.PorTratar,
                TipoMovimiento = "Salida",
                Cantidad = desposte.PesoOrigen,
                StockAnterior = anteriorOrigen,
                StockNuevo = anteriorOrigen - desposte.PesoOrigen,
                Referencia = $"Desposte #{desposte.Id}",
                UsuarioEmail = desposte.UsuarioEmail,
                FechaUtc = DateTime.UtcNow
            });

            foreach (var det in desposte.Detalles)
            {
                var invDest = await _context.Inventarios.FirstOrDefaultAsync(i =>
                    i.SucursalId == desposte.SucursalId && i.ProductoId == det.ProductoDestinoId && i.TipoBodega == det.TipoBodegaDestino);
                var anterior = invDest?.CantidadActual ?? 0m;
                if (invDest is null)
                {
                    invDest = new Inventario
                    {
                        SucursalId = desposte.SucursalId,
                        ProductoId = det.ProductoDestinoId,
                        TipoBodega = det.TipoBodegaDestino,
                        CantidadActual = det.PesoObtenido,
                        UltimaActualizacionUtc = DateTime.UtcNow
                    };
                    _context.Inventarios.Add(invDest);
                }
                else
                {
                    invDest.CantidadActual += det.PesoObtenido;
                    invDest.UltimaActualizacionUtc = DateTime.UtcNow;
                }

                _context.MovimientosInventario.Add(new MovimientoInventario
                {
                    SucursalId = desposte.SucursalId,
                    ProductoId = det.ProductoDestinoId,
                    TipoBodega = det.TipoBodegaDestino,
                    TipoMovimiento = "Entrada",
                    Cantidad = det.PesoObtenido,
                    StockAnterior = anterior,
                    StockNuevo = anterior + det.PesoObtenido,
                    Referencia = $"Desposte #{desposte.Id}",
                    UsuarioEmail = desposte.UsuarioEmail,
                    FechaUtc = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            var porcentajeMerma = desposte.PesoOrigen > 0 ? (desposte.PesoMerma / desposte.PesoOrigen) * 100m : 0m;

            await _mongo.RegistrarLogAsync(new LogAuditoriaDoc
            {
                Entidad = "Desposte",
                EntidadId = desposte.Id,
                Accion = "Crear",
                SucursalId = desposte.SucursalId,
                UsuarioEmail = desposte.UsuarioEmail,
                FechaUtc = DateTime.UtcNow,
                Resumen = $"Desposte #{desposte.Id} registrado. Merma {desposte.PesoMerma:N3} ({porcentajeMerma:N2}%).",
                Metadatos = new Dictionary<string, string>
                {
                    ["ProductoOrigenId"] = desposte.ProductoOrigenId.ToString(),
                    ["PesoOrigen"] = desposte.PesoOrigen.ToString("0.###"),
                    ["PesoMerma"] = desposte.PesoMerma.ToString("0.###"),
                    ["PorcentajeMerma"] = porcentajeMerma.ToString("0.##")
                }
            });

            if (porcentajeMerma > 15m)
            {
                await _mongo.RegistrarAlertaAsync(new AlertaMetricaOperativaDoc
                {
                    SucursalId = desposte.SucursalId,
                    TipoAlerta = "MermaAlta",
                    Severidad = "Warning",
                    EntidadOrigen = "Desposte",
                    EntidadId = desposte.Id,
                    Mensaje = $"Merma alta en desposte #{desposte.Id}: {porcentajeMerma:N2}% (umbral 15%).",
                    ValorDetectado = Math.Round(porcentajeMerma, 2),
                    UmbralEsperado = 15m,
                    Resuelta = false,
                    FechaUtc = DateTime.UtcNow
                });
            }

            TempData["Success"] = $"Desposte #{desposte.Id} registrado. Merma: {desposte.PesoMerma:N3}.";
            return RedirectToAction(nameof(Index));
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    [HttpGet]
    public async Task<IActionResult> CatalogoDesposteJson()
    {
        var sucursalId = await ObtenerSucursalActivaIdAsync();

        var productos = await _context.Productos.AsNoTracking()
            .Where(p => p.Activo)
            .OrderBy(p => p.Nombre)
            .Select(p => new
            {
                id = p.Id,
                codigo = p.Codigo,
                nombre = p.Nombre,
                descripcion = p.Codigo + " - " + p.Nombre + " (" + p.UnidadMedida + ")",
                unidadMedida = p.UnidadMedida
            })
            .ToListAsync();

        var stockPorTratar = await _context.Inventarios.AsNoTracking()
            .Where(i => i.SucursalId == sucursalId && i.TipoBodega == TipoBodega.PorTratar)
            .Select(i => new { i.ProductoId, stock = i.CantidadActual })
            .ToListAsync();

        var origenes = productos
            .Select(p => new
            {
                p.id,
                p.codigo,
                p.nombre,
                p.descripcion,
                p.unidadMedida,
                stockPorTratar = stockPorTratar.Where(s => s.ProductoId == p.id).Select(s => s.stock).FirstOrDefault()
            })
            .Where(p => p.stockPorTratar > 0)
            .ToList();

        return Json(new { sucursalId, origenes, destinos = productos });
    }

    private async Task CargarCombos(int? productoOrigenId = null)
    {
        var productos = await _context.Productos.Where(p => p.Activo).OrderBy(p => p.Nombre)
            .Select(p => new { p.Id, Nombre = p.Codigo + " - " + p.Nombre + " (" + p.UnidadMedida + ")" }).ToListAsync();
        ViewBag.ProductosOrigen = new SelectList(productos, "Id", "Nombre", productoOrigenId);
        ViewBag.Productos = productos;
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

