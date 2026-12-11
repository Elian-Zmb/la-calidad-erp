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

[Authorize(Roles = "Administrador,CajeroVendedor")]
public class VentasController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IUserSessionService _session;
    private readonly IMongoPersistenciaService _mongo;

    public VentasController(ApplicationDbContext context, IUserSessionService session, IMongoPersistenciaService mongo)
    {
        _context = context;
        _session = session;
        _mongo = mongo;
    }

    public async Task<IActionResult> Index(DateTime? desde, DateTime? hasta, string? q, int page = 1)
    {
        const int pageSize = 10;
        page = page < 1 ? 1 : page;
        var sucursalId = await ObtenerSucursalActivaIdAsync();

        var query = _context.Ventas.AsNoTracking()
            .Include(v => v.Cliente)
            .Include(v => v.Sucursal)
            .Where(v => v.SucursalId == sucursalId);

        if (desde.HasValue)
        {
            var d = DateTime.SpecifyKind(desde.Value.Date, DateTimeKind.Utc);
            query = query.Where(v => v.FechaUtc >= d);
        }
        if (hasta.HasValue)
        {
            var h = DateTime.SpecifyKind(hasta.Value.Date.AddDays(1), DateTimeKind.Utc);
            query = query.Where(v => v.FechaUtc < h);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(v => (v.Cliente != null && (EF.Functions.ILike(v.Cliente.Nombre, term) || EF.Functions.ILike(v.Cliente.Identificacion, term)))
                || EF.Functions.ILike(v.NumeroComprobante, term));
        }

        ViewBag.TotalPeriodo = await query.SumAsync(v => (decimal?)v.Total) ?? 0m;
        ViewBag.CantidadTickets = await query.CountAsync();
        ViewBag.TicketPromedio = ViewBag.CantidadTickets > 0 ? (decimal)ViewBag.TotalPeriodo / (int)ViewBag.CantidadTickets : 0m;

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var items = await query.OrderByDescending(v => v.FechaUtc).ThenByDescending(v => v.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Desde = desde?.ToString("yyyy-MM-dd");
        ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd");
        ViewBag.Query = q;
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.Total = total;
        return View(items);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();
        var venta = await _context.Ventas.AsNoTracking()
            .Include(v => v.Cliente)
            .Include(v => v.Sucursal)
            .Include(v => v.Detalles).ThenInclude(d => d.Producto)
            .FirstOrDefaultAsync(v => v.Id == id.Value);
        if (venta is null) return NotFound();
        return View(venta);
    }

    public async Task<IActionResult> Comprobante(int? id) => await Details(id);

    public async Task<IActionResult> Create()
    {
        await CargarCombos();
        var venta = new Venta
        {
            SucursalId = await ObtenerSucursalActivaIdAsync(),
            FechaUtc = DateTime.UtcNow,
            Detalles = new List<DetalleVenta> { new() { Cantidad = 1, PrecioUnitario = 0 } }
        };
        // preseleccionar consumidor final
        var cf = await _context.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.EsConsumidorFinal);
        if (cf != null) venta.ClienteId = cf.Id;
        return View(venta);
    }

        [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Venta venta)
    {
        // Limpiar claves de ModelState que no vienen del formulario o se calculan en servidor
        foreach (var key in ModelState.Keys.Where(k =>
            k == nameof(Venta.NumeroComprobante) ||
            k == nameof(Venta.SucursalId) ||
            k == nameof(Venta.Sucursal) ||
            k == nameof(Venta.Cliente) ||
            k == nameof(Venta.UsuarioEmail) ||
            k == nameof(Venta.FechaUtc) ||
            k == nameof(Venta.Total) ||
            k.StartsWith("Detalles[", StringComparison.Ordinal)).ToList())
        {
            ModelState.Remove(key);
        }

        venta.SucursalId = await ObtenerSucursalActivaIdAsync();
        venta.UsuarioEmail = User.Identity?.Name;
        venta.FechaUtc = DateTime.UtcNow;
        venta.NumeroComprobante ??= string.Empty;

        venta.Detalles = (venta.Detalles ?? new List<DetalleVenta>())
            .Where(d => d.Cantidad > 0 && (d.ProductoId.HasValue || !string.IsNullOrWhiteSpace(d.DescripcionServicio) || d.PrecioUnitario > 0))
            .ToList();

        if (!venta.Detalles.Any())
            ModelState.AddModelError(string.Empty, "Debe agregar al menos un ítem a la venta.");

        // Normalizar detalles
        var detallesList = venta.Detalles.ToList();
        venta.Detalles = detallesList;
        for (int i = 0; i < detallesList.Count; i++)
        {
            var d = detallesList[i];
            if (d.ProductoId.HasValue && d.ProductoId.Value <= 0) d.ProductoId = null;
            if (d.ProductoId.HasValue)
            {
                d.DescripcionServicio = string.IsNullOrWhiteSpace(d.DescripcionServicio) ? null : d.DescripcionServicio.Trim();
            }
            else
            {
                d.DescripcionServicio = d.DescripcionServicio?.Trim();
                if (string.IsNullOrWhiteSpace(d.DescripcionServicio))
                    ModelState.AddModelError(string.Empty, $"La descripción del servicio es obligatoria en la línea {i + 1} cuando no se selecciona un producto.");
            }
            if (d.Cantidad <= 0)
                ModelState.AddModelError(string.Empty, $"La cantidad de la línea {i + 1} debe ser mayor a cero.");
            if (d.PrecioUnitario < 0)
                ModelState.AddModelError(string.Empty, $"El precio unitario de la línea {i + 1} no puede ser negativo.");
            d.Subtotal = Math.Round(d.Cantidad * d.PrecioUnitario, 2);
        }
        venta.Total = venta.Detalles.Sum(d => d.Subtotal);

        var cliente = await _context.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == venta.ClienteId);
        if (cliente is null)
            ModelState.AddModelError(nameof(Venta.ClienteId), "Debe seleccionar un cliente válido.");
        else if (venta.Total > 50.00m && cliente.EsConsumidorFinal)
            ModelState.AddModelError(string.Empty, "La venta supera $50.00. Para montos mayores a $50.00 no se permite Consumidor Final: seleccione o registre un cliente identificado (cédula/RUC).");

        // Validar stock para productos (bodega Venta)
        var productoIds = venta.Detalles.Where(d => d.ProductoId.HasValue).Select(d => d.ProductoId!.Value).Distinct().ToList();
        var productos = await _context.Productos.Where(p => productoIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        var inventarios = await _context.Inventarios
            .Where(i => i.SucursalId == venta.SucursalId && i.TipoBodega == TipoBodega.Venta && productoIds.Contains(i.ProductoId))
            .ToDictionaryAsync(i => i.ProductoId);

        foreach (var grp in venta.Detalles.Where(d => d.ProductoId.HasValue).GroupBy(d => d.ProductoId!.Value))
        {
            var pid = grp.Key;
            if (!productos.ContainsKey(pid))
            {
                ModelState.AddModelError(string.Empty, $"El producto seleccionado (ID {pid}) no existe.");
                continue;
            }
            var requerido = grp.Sum(x => x.Cantidad);
            var disponible = inventarios.TryGetValue(pid, out var inv) ? inv.CantidadActual : 0m;
            if (disponible < requerido)
            {
                var nombre = productos[pid].Nombre;
                ModelState.AddModelError(string.Empty, $"Stock insuficiente en bodega Venta para '{nombre}'. Requerido: {requerido:N3}, Disponible: {disponible:N3}.");
            }
        }

        if (!ModelState.IsValid)
        {
            await CargarCombos(venta.ClienteId);
            if (!venta.Detalles.Any()) venta.Detalles.Add(new DetalleVenta { Cantidad = 1 });
            return View(venta);
        }

        var alertasStockBajo = new List<AlertaMetricaOperativaDoc>();

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            venta.NumeroComprobante = await GenerarNumeroComprobanteAsync();
            _context.Ventas.Add(venta);
            await _context.SaveChangesAsync(); // genera Venta.Id

            foreach (var grp in venta.Detalles.Where(d => d.ProductoId.HasValue).GroupBy(d => d.ProductoId!.Value))
            {
                var pid = grp.Key;
                var cantidad = grp.Sum(x => x.Cantidad);
                var inv = await _context.Inventarios.FirstAsync(i => i.SucursalId == venta.SucursalId && i.ProductoId == pid && i.TipoBodega == TipoBodega.Venta);
                var anterior = inv.CantidadActual;
                if (anterior < cantidad)
                    throw new InvalidOperationException("Stock insuficiente durante la confirmación de la venta.");

                inv.CantidadActual -= cantidad;
                inv.UltimaActualizacionUtc = DateTime.UtcNow;

                _context.MovimientosInventario.Add(new MovimientoInventario
                {
                    SucursalId = venta.SucursalId,
                    ProductoId = pid,
                    TipoBodega = TipoBodega.Venta,
                    TipoMovimiento = "Salida",
                    Cantidad = cantidad,
                    StockAnterior = anterior,
                    StockNuevo = anterior - cantidad,
                    Referencia = $"Venta {venta.NumeroComprobante}",
                    UsuarioEmail = venta.UsuarioEmail,
                    FechaUtc = DateTime.UtcNow
                });

                if (productos.TryGetValue(pid, out var prod) && inv.CantidadActual < prod.StockMinimo)
                {
                    alertasStockBajo.Add(new AlertaMetricaOperativaDoc
                    {
                        SucursalId = venta.SucursalId,
                        TipoAlerta = "StockBajo",
                        Severidad = inv.CantidadActual <= 0 ? "Critical" : "Warning",
                        EntidadOrigen = "Inventario",
                        EntidadId = inv.Id,
                        Mensaje = $"Stock bajo para '{prod.Nombre}' en bodega Venta tras venta {venta.NumeroComprobante}. Stock actual: {inv.CantidadActual:N3}, mínimo: {prod.StockMinimo:N3}.",
                        ValorDetectado = inv.CantidadActual,
                        UmbralEsperado = prod.StockMinimo,
                        Resuelta = false,
                        FechaUtc = DateTime.UtcNow
                    });
                }
            }

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            var sucursalNombre = await _context.Sucursales.AsNoTracking()
                .Where(s => s.Id == venta.SucursalId).Select(s => s.Nombre).FirstOrDefaultAsync() ?? string.Empty;

            await _mongo.RegistrarSnapshotVentaAsync(new SnapshotComprobanteDoc
            {
                VentaId = venta.Id,
                NumeroComprobante = venta.NumeroComprobante,
                SucursalId = venta.SucursalId,
                SucursalNombre = sucursalNombre,
                ClienteId = cliente!.Id,
                ClienteNombre = cliente.Nombre,
                ClienteIdentificacion = cliente.Identificacion,
                TipoCliente = cliente.TipoCliente.ToString(),
                Total = venta.Total,
                UsuarioEmail = venta.UsuarioEmail,
                FechaUtc = venta.FechaUtc,
                Detalles = venta.Detalles.Select(d => new SnapshotDetalleDoc
                {
                    ProductoId = d.ProductoId,
                    Descripcion = d.ProductoId.HasValue
                        ? (productos.TryGetValue(d.ProductoId.Value, out var p) ? $"{p.Codigo} - {p.Nombre}" : $"Producto #{d.ProductoId}")
                        : (d.DescripcionServicio ?? "Servicio"),
                    Cantidad = d.Cantidad,
                    PrecioUnitario = d.PrecioUnitario,
                    Subtotal = d.Subtotal
                }).ToList()
            });

            await _mongo.RegistrarLogAsync(new LogAuditoriaDoc
            {
                Entidad = "Venta",
                EntidadId = venta.Id,
                Accion = "Crear",
                SucursalId = venta.SucursalId,
                UsuarioEmail = venta.UsuarioEmail,
                FechaUtc = DateTime.UtcNow,
                Resumen = $"Venta {venta.NumeroComprobante} registrada. Total {venta.Total:N2}.",
                Metadatos = new Dictionary<string, string>
                {
                    ["ClienteId"] = venta.ClienteId.ToString(),
                    ["NumeroComprobante"] = venta.NumeroComprobante,
                    ["CantidadLineas"] = venta.Detalles.Count.ToString()
                }
            });

            foreach (var alerta in alertasStockBajo)
            {
                await _mongo.RegistrarAlertaAsync(alerta);
            }

            _session.SetUltimaVentaId(venta.Id);
            TempData["Success"] = $"Venta {venta.NumeroComprobante} registrada correctamente.";
            return RedirectToAction(nameof(Details), new { id = venta.Id });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
    private async Task<string> GenerarNumeroComprobanteAsync()
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"V-{year}-";
        var ultimo = await _context.Ventas.AsNoTracking()
            .Where(v => v.NumeroComprobante.StartsWith(prefix))
            .OrderByDescending(v => v.NumeroComprobante)
            .Select(v => v.NumeroComprobante)
            .FirstOrDefaultAsync();

        int next = 1;
        if (!string.IsNullOrEmpty(ultimo) && ultimo.Length > prefix.Length)
        {
            var numPart = ultimo.Substring(prefix.Length);
            if (int.TryParse(numPart, out var n)) next = n + 1;
        }
        return $"{prefix}{next:000000}";
    }

    [HttpGet]
    public async Task<IActionResult> CatalogoPosJson()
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
                descripcion = p.Codigo + " - " + p.Nombre,
                precioMinorista = p.PrecioMinorista,
                precioMayorista = p.PrecioMayorista,
                unidadMedida = p.UnidadMedida,
                stockVenta = _context.Inventarios
                    .Where(i => i.SucursalId == sucursalId && i.ProductoId == p.Id && i.TipoBodega == TipoBodega.Venta)
                    .Select(i => (decimal?)i.CantidadActual)
                    .FirstOrDefault() ?? 0m
            })
            .ToListAsync();

        var clientes = await _context.Clientes.AsNoTracking()
            .Where(c => c.Activo)
            .OrderBy(c => c.EsConsumidorFinal ? 0 : 1).ThenBy(c => c.Nombre)
            .Select(c => new
            {
                id = c.Id,
                nombre = c.Nombre,
                identificacion = c.Identificacion,
                tipoCliente = c.TipoCliente.ToString(),
                tipoClienteValor = (int)c.TipoCliente,
                esConsumidorFinal = c.EsConsumidorFinal
            })
            .ToListAsync();

        return Json(new { sucursalId, productos, clientes });
    }

    private async Task CargarCombos(int? clienteId = null)
    {
        var clientes = await _context.Clientes.AsNoTracking().Where(c => c.Activo).OrderBy(c => c.EsConsumidorFinal ? 0 : 1).ThenBy(c => c.Nombre)
            .Select(c => new { c.Id, Nombre = c.Identificacion + " - " + c.Nombre + " (" + c.TipoCliente + ")" })
            .ToListAsync();
        ViewBag.Clientes = new SelectList(clientes, "Id", "Nombre", clienteId);
        ViewBag.ClientesData = await _context.Clientes.AsNoTracking().Where(c => c.Activo)
            .Select(c => new { c.Id, c.TipoCliente, c.EsConsumidorFinal, c.Nombre, c.Identificacion }).ToListAsync();
        ViewBag.Productos = await _context.Productos.AsNoTracking().Where(p => p.Activo).OrderBy(p => p.Nombre)
            .Select(p => new { p.Id, Nombre = p.Codigo + " - " + p.Nombre, p.PrecioMinorista, p.PrecioMayorista, p.UnidadMedida, p.Codigo })
            .ToListAsync();
    }

    private async Task<int> ObtenerSucursalActivaIdAsync()
    {
        var id = _session.GetSucursalActivaId();
        if (id.HasValue && await _context.Sucursales.AnyAsync(s => s.Id == id.Value && s.Activa)) return id.Value;
        var primera = await _context.Sucursales.Where(s => s.Activa).OrderBy(s => s.Id).Select(s => s.Id).FirstOrDefaultAsync();
        if (primera == 0) throw new InvalidOperationException("No existe una sucursal activa.");
        _session.SetSucursalActivaId(primera);
        return primera;
    }
}




