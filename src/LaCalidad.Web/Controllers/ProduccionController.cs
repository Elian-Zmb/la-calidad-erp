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
public class ProduccionController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IUserSessionService _session;
    private readonly IMongoPersistenciaService _mongo;

    public ProduccionController(ApplicationDbContext context, IUserSessionService session, IMongoPersistenciaService mongo)
    {
        _context = context;
        _session = session;
        _mongo = mongo;
    }

    // ===== RECETAS =====
    public async Task<IActionResult> Recetas(string? q, int page = 1)
    {
        const int pageSize = 10;
        page = page < 1 ? 1 : page;
        var query = _context.Recetas.AsNoTracking()
            .Include(r => r.ProductoTerminado)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(r => EF.Functions.ILike(r.Nombre, term) ||
                (r.ProductoTerminado != null && EF.Functions.ILike(r.ProductoTerminado.Nombre, term)));
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var items = await query.OrderBy(r => r.Nombre)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Query = q;
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.Total = total;
        return View(items);
    }

    public async Task<IActionResult> RecetaDetails(int? id)
    {
        if (id is null) return NotFound();
        var receta = await _context.Recetas.AsNoTracking()
            .Include(r => r.ProductoTerminado)
            .Include(r => r.Detalles).ThenInclude(d => d.ProductoInsumo)
            .FirstOrDefaultAsync(r => r.Id == id.Value);
        if (receta is null) return NotFound();
        return View(receta);
    }

    public async Task<IActionResult> CrearReceta()
    {
        await CargarProductosReceta();
        var model = new Receta
        {
            RendimientoEsperado = 1,
            Activa = true,
            Detalles = new List<DetalleReceta> { new() { CantidadRequerida = 1 } }
        };
        return View(model);
    }

        [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearReceta(Receta receta)
    {
        foreach (var key in ModelState.Keys.Where(k => k.StartsWith("Detalles[", StringComparison.Ordinal) || k == nameof(Receta.ProductoTerminado) || k == nameof(Receta.Lotes)).ToList())
            ModelState.Remove(key);

        receta.Detalles = (receta.Detalles ?? new List<DetalleReceta>())
            .Where(d => d.ProductoInsumoId > 0 && d.CantidadRequerida > 0)
            .ToList();

        if (!receta.Detalles.Any())
            ModelState.AddModelError(string.Empty, "Debe agregar al menos un insumo.");

        if (await _context.Recetas.AnyAsync(r => r.Nombre == receta.Nombre))
            ModelState.AddModelError(nameof(Receta.Nombre), "Ya existe una receta con este nombre.");

        if (!ModelState.IsValid)
        {
            await CargarProductosReceta(receta.ProductoTerminadoId);
            if (!receta.Detalles.Any()) receta.Detalles.Add(new DetalleReceta { CantidadRequerida = 1 });
            return View(receta);
        }

        _context.Recetas.Add(receta);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Receta creada correctamente.";
        return RedirectToAction(nameof(Recetas));
    }

    // ===== LOTES =====
    public async Task<IActionResult> Lotes(int page = 1)
    {
        const int pageSize = 10;
        page = page < 1 ? 1 : page;
        var sucursalId = await ObtenerSucursalActivaIdAsync();

        var query = _context.LotesProduccion.AsNoTracking()
            .Include(l => l.Sucursal)
            .Include(l => l.Receta).ThenInclude(r => r!.ProductoTerminado)
            .Where(l => l.SucursalId == sucursalId);

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var items = await query
            .OrderByDescending(l => l.FechaUtc).ThenByDescending(l => l.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.Total = total;
        return View(items);
    }

    public async Task<IActionResult> LoteDetails(int? id)
    {
        if (id is null) return NotFound();
        var lote = await _context.LotesProduccion.AsNoTracking()
            .Include(l => l.Sucursal)
            .Include(l => l.Receta).ThenInclude(r => r!.ProductoTerminado)
            .Include(l => l.Receta).ThenInclude(r => r!.Detalles).ThenInclude(d => d.ProductoInsumo)
            .FirstOrDefaultAsync(l => l.Id == id.Value);
        if (lote is null) return NotFound();
        return View(lote);
    }

    public async Task<IActionResult> CrearLote()
    {
        await CargarRecetas();
        var model = new LoteProduccion
        {
            SucursalId = await ObtenerSucursalActivaIdAsync(),
            FactorEscala = 1m,
            CantidadProducida = 1m,
            CodigoLote = GenerarCodigoLote()
        };
        return View(model);
    }

        [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearLote(LoteProduccion lote)
    {
        // Limpiar campos calculados/server-side para evitar falsos inválidos en ModelState
        ModelState.Remove(nameof(LoteProduccion.SucursalId));
        ModelState.Remove(nameof(LoteProduccion.Sucursal));
        ModelState.Remove(nameof(LoteProduccion.Receta));
        ModelState.Remove(nameof(LoteProduccion.CantidadProducida));
        ModelState.Remove(nameof(LoteProduccion.CostoTotalEstimado));
        ModelState.Remove(nameof(LoteProduccion.CostoUnitario));
        ModelState.Remove(nameof(LoteProduccion.UsuarioEmail));
        ModelState.Remove(nameof(LoteProduccion.FechaUtc));

        lote.SucursalId = await ObtenerSucursalActivaIdAsync();
        lote.UsuarioEmail = User.Identity?.Name;
        lote.FechaUtc = DateTime.UtcNow;
        if (string.IsNullOrWhiteSpace(lote.CodigoLote))
            lote.CodigoLote = GenerarCodigoLote();

        if (await _context.LotesProduccion.AnyAsync(l => l.CodigoLote == lote.CodigoLote))
            ModelState.AddModelError(nameof(LoteProduccion.CodigoLote), "Ya existe un lote con este código.");

        var receta = await _context.Recetas
            .Include(r => r.Detalles).ThenInclude(d => d.ProductoInsumo)
            .Include(r => r.ProductoTerminado)
            .FirstOrDefaultAsync(r => r.Id == lote.RecetaId && r.Activa);

        if (receta is null)
            ModelState.AddModelError(nameof(LoteProduccion.RecetaId), "Seleccione una receta activa válida.");
        else if (!receta.Detalles.Any())
            ModelState.AddModelError(nameof(LoteProduccion.RecetaId), "La receta no tiene insumos configurados.");

        if (lote.FactorEscala <= 0) ModelState.AddModelError(nameof(LoteProduccion.FactorEscala), "El factor de escala debe ser mayor a cero.");

        // Calcular cantidad producida y validar stock de insumos
        decimal costoTotal = 0m;
        if (receta != null && receta.Detalles.Any() && lote.FactorEscala > 0)
        {
            lote.CantidadProducida = Math.Round(receta.RendimientoEsperado * lote.FactorEscala, 3);
            if (lote.CantidadProducida <= 0)
                ModelState.AddModelError(nameof(LoteProduccion.CantidadProducida), "La cantidad producida debe ser mayor a cero.");

            foreach (var det in receta.Detalles)
            {
                var requerido = Math.Round(det.CantidadRequerida * lote.FactorEscala, 3);
                var inv = await _context.Inventarios.AsNoTracking().FirstOrDefaultAsync(i =>
                    i.SucursalId == lote.SucursalId && i.ProductoId == det.ProductoInsumoId && i.TipoBodega == TipoBodega.Produccion);
                var disponible = inv?.CantidadActual ?? 0m;
                if (disponible < requerido)
                {
                    ModelState.AddModelError(string.Empty,
                        $"Stock insuficiente de insumo '{det.ProductoInsumo?.Nombre}' en bodega Producción. Requerido: {requerido:N3}, Disponible: {disponible:N3}.");
                }

                var ultimoCosto = await _context.DetallesCompra.AsNoTracking()
                    .Where(dc => dc.ProductoId == det.ProductoInsumoId)
                    .OrderByDescending(dc => dc.Id)
                    .Select(dc => (decimal?)dc.CostoUnitario)
                    .FirstOrDefaultAsync() ?? 0m;
                costoTotal += requerido * ultimoCosto;
            }
        }

        if (!ModelState.IsValid)
        {
            await CargarRecetas(lote.RecetaId);
            return View(lote);
        }

        lote.CostoTotalEstimado = Math.Round(costoTotal, 2);
        lote.CostoUnitario = lote.CantidadProducida > 0 ? Math.Round(lote.CostoTotalEstimado / lote.CantidadProducida, 2) : 0m;

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            _context.LotesProduccion.Add(lote);
            await _context.SaveChangesAsync();

            foreach (var det in receta!.Detalles)
            {
                var requerido = Math.Round(det.CantidadRequerida * lote.FactorEscala, 3);
                var invInsumo = await _context.Inventarios.FirstAsync(i =>
                    i.SucursalId == lote.SucursalId && i.ProductoId == det.ProductoInsumoId && i.TipoBodega == TipoBodega.Produccion);
                var anterior = invInsumo.CantidadActual;
                invInsumo.CantidadActual -= requerido;
                invInsumo.UltimaActualizacionUtc = DateTime.UtcNow;

                _context.MovimientosInventario.Add(new MovimientoInventario
                {
                    SucursalId = lote.SucursalId,
                    ProductoId = det.ProductoInsumoId,
                    TipoBodega = TipoBodega.Produccion,
                    TipoMovimiento = "Salida",
                    Cantidad = requerido,
                    StockAnterior = anterior,
                    StockNuevo = anterior - requerido,
                    Referencia = $"Lote {lote.CodigoLote}",
                    UsuarioEmail = lote.UsuarioEmail,
                    FechaUtc = DateTime.UtcNow
                });
            }

            // Entrada producto terminado a bodega Venta
            var invProd = await _context.Inventarios.FirstOrDefaultAsync(i =>
                i.SucursalId == lote.SucursalId && i.ProductoId == receta.ProductoTerminadoId && i.TipoBodega == TipoBodega.Venta);
            var anteriorProd = invProd?.CantidadActual ?? 0m;
            if (invProd is null)
            {
                invProd = new Inventario
                {
                    SucursalId = lote.SucursalId,
                    ProductoId = receta.ProductoTerminadoId,
                    TipoBodega = TipoBodega.Venta,
                    CantidadActual = lote.CantidadProducida,
                    UltimaActualizacionUtc = DateTime.UtcNow
                };
                _context.Inventarios.Add(invProd);
            }
            else
            {
                invProd.CantidadActual += lote.CantidadProducida;
                invProd.UltimaActualizacionUtc = DateTime.UtcNow;
            }

            _context.MovimientosInventario.Add(new MovimientoInventario
            {
                SucursalId = lote.SucursalId,
                ProductoId = receta.ProductoTerminadoId,
                TipoBodega = TipoBodega.Venta,
                TipoMovimiento = "Entrada",
                Cantidad = lote.CantidadProducida,
                StockAnterior = anteriorProd,
                StockNuevo = anteriorProd + lote.CantidadProducida,
                Referencia = $"Lote {lote.CodigoLote}",
                UsuarioEmail = lote.UsuarioEmail,
                FechaUtc = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            await _mongo.RegistrarLogAsync(new LogAuditoriaDoc
            {
                Entidad = "LoteProduccion",
                EntidadId = lote.Id,
                Accion = "Crear",
                SucursalId = lote.SucursalId,
                UsuarioEmail = lote.UsuarioEmail,
                FechaUtc = DateTime.UtcNow,
                Resumen = $"Lote {lote.CodigoLote} registrado. Receta {receta.Nombre}, cantidad {lote.CantidadProducida:N3}.",
                Metadatos = new Dictionary<string, string>
                {
                    ["RecetaId"] = lote.RecetaId.ToString(),
                    ["CodigoLote"] = lote.CodigoLote,
                    ["CantidadProducida"] = lote.CantidadProducida.ToString("0.###"),
                    ["CostoUnitario"] = lote.CostoUnitario.ToString("0.##")
                }
            });

            TempData["Success"] = $"Lote {lote.CodigoLote} registrado. Costo unitario: ${lote.CostoUnitario:N2}. Puede registrar su ficha técnica en Analítica NoSQL.";
            return RedirectToAction(nameof(Lotes));
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private async Task CargarProductosReceta(int? productoTerminadoId = null)
    {
        var productos = await _context.Productos.Where(p => p.Activo).OrderBy(p => p.Nombre)
            .Select(p => new { p.Id, Nombre = p.Codigo + " - " + p.Nombre + " (" + p.UnidadMedida + ")" }).ToListAsync();
        ViewBag.ProductosTerminados = new SelectList(productos, "Id", "Nombre", productoTerminadoId);
        ViewBag.Productos = productos;
    }

    private async Task CargarRecetas(int? recetaId = null)
    {
        ViewBag.Recetas = new SelectList(
            await _context.Recetas.Where(r => r.Activa).OrderBy(r => r.Nombre).ToListAsync(),
            "Id", "Nombre", recetaId);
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

    private static string GenerarCodigoLote() => $"LOT-{DateTime.UtcNow:yyyyMMddHHmmss}";
}


