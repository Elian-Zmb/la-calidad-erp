using LaCalidad.Web.Data;
using LaCalidad.Web.Models.Mongo;
using LaCalidad.Web.Services.Mongo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace LaCalidad.Web.Controllers;

[Authorize(Roles = "Administrador,BodegueroProduccion")]
public class AnaliticaNoSqlController : Controller
{
    private readonly IMongoAnalyticsService _analytics;
    private readonly IMongoPersistenciaService _persistencia;
    private readonly MongoDbContext _mongo;
    private readonly ApplicationDbContext _sql;
    private readonly ILogger<AnaliticaNoSqlController> _logger;

    public AnaliticaNoSqlController(
        IMongoAnalyticsService analytics,
        IMongoPersistenciaService persistencia,
        MongoDbContext mongo,
        ApplicationDbContext sql,
        ILogger<AnaliticaNoSqlController> logger)
    {
        _analytics = analytics;
        _persistencia = persistencia;
        _mongo = mongo;
        _sql = sql;
        _logger = logger;
    }

    public async Task<IActionResult> Index(DateTime? desde, DateTime? hasta, bool soloNoResueltas = false)
    {
        var desdeUtc = desde.HasValue ? DateTime.SpecifyKind(desde.Value.Date, DateTimeKind.Utc) : (DateTime?)null;
        var hastaUtc = hasta.HasValue ? DateTime.SpecifyKind(hasta.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc) : (DateTime?)null;

        var vm = new AnaliticaNoSqlViewModel
        {
            Desde = desde,
            Hasta = hasta,
            SoloNoResueltas = soloNoResueltas,
            MongoConfigurado = _mongo.IsConfigured,
            Auditoria = await _analytics.ObtenerActividadAuditoriaAsync(desdeUtc, hastaUtc),
            TopProductos = await _analytics.ObtenerTopProductosDesdeSnapshotsAsync(10),
            ResumenAlertas = await _analytics.ObtenerResumenAlertasOperativasAsync(soloNoResueltas),
            ControlCalidad = await _analytics.ObtenerControlCalidadRecetasAsync(),
            AlertasRecientes = await ObtenerAlertasRecientesAsync(soloNoResueltas),
            LotesDisponibles = await _sql.LotesProduccion.AsNoTracking()
                .Include(l => l.Receta)
                .OrderByDescending(l => l.FechaUtc)
                .Take(30)
                .Select(l => new SelectListItem
                {
                    Value = l.Id.ToString(),
                    Text = $"{l.CodigoLote} - {(l.Receta != null ? l.Receta.Nombre : "Receta")}"
                }).ToListAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolverAlerta(string id, bool soloNoResueltas = false)
    {
        if (!_mongo.IsConfigured)
        {
            TempData["Error"] = "MongoDB no está configurado.";
            return RedirectToAction(nameof(Index), new { soloNoResueltas });
        }

        try
        {
            var filter = Builders<AlertaMetricaOperativaDoc>.Filter.Eq(x => x.Id, id);
            var update = Builders<AlertaMetricaOperativaDoc>.Update.Set(x => x.Resuelta, true);
            await _mongo.AlertasMetricasOperativas.UpdateOneAsync(filter, update);
            TempData["Success"] = "Alerta marcada como resuelta.";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo resolver la alerta {AlertaId}.", id);
            TempData["Error"] = "No se pudo resolver la alerta en MongoDB.";
        }

        return RedirectToAction(nameof(Index), new { soloNoResueltas });
    }

    public async Task<IActionResult> CrearFichaTecnica(int? loteProduccionId)
    {
        await CargarLotes(loteProduccionId);
        var model = new CrearFichaTecnicaViewModel { LoteProduccionId = loteProduccionId };
        if (loteProduccionId.HasValue)
        {
            var lote = await _sql.LotesProduccion.AsNoTracking().Include(l => l.Receta).FirstOrDefaultAsync(l => l.Id == loteProduccionId.Value);
            if (lote != null)
            {
                model.RecetaId = lote.RecetaId;
                model.NombreReceta = lote.Receta?.Nombre ?? string.Empty;
                model.CodigoLote = lote.CodigoLote;
            }
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearFichaTecnica(CrearFichaTecnicaViewModel model)
    {
        if (model.LoteProduccionId.HasValue)
        {
            var lote = await _sql.LotesProduccion.AsNoTracking().Include(l => l.Receta).FirstOrDefaultAsync(l => l.Id == model.LoteProduccionId.Value);
            if (lote is null)
            {
                ModelState.AddModelError(nameof(model.LoteProduccionId), "El lote seleccionado no existe.");
            }
            else
            {
                model.RecetaId = lote.RecetaId;
                model.NombreReceta = lote.Receta?.Nombre ?? model.NombreReceta;
                model.CodigoLote = lote.CodigoLote;
            }
        }

        if (string.IsNullOrWhiteSpace(model.NombreReceta))
            ModelState.AddModelError(nameof(model.NombreReceta), "El nombre de receta es obligatorio.");

        if (!ModelState.IsValid)
        {
            await CargarLotes(model.LoteProduccionId);
            return View(model);
        }

        var parametros = ParsearLineas(model.ParametrosProcesoTexto);
        var ingredientes = (model.IngredientesAdicionalesTexto ?? string.Empty)
            .Split(new[] { '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var doc = new FichaTecnicaProduccionDoc
        {
            RecetaId = model.RecetaId,
            LoteProduccionId = model.LoteProduccionId,
            NombreReceta = model.NombreReceta.Trim(),
            CodigoLote = string.IsNullOrWhiteSpace(model.CodigoLote) ? null : model.CodigoLote.Trim(),
            ParametrosProceso = parametros,
            ControlCalidad = new ControlCalidadEmbebido
            {
                Color = model.Color?.Trim(),
                Textura = model.Textura?.Trim(),
                Olor = model.Olor?.Trim(),
                Aprobado = model.Aprobado,
                Observaciones = model.ObservacionesCalidad?.Trim()
            },
            IngredientesAdicionales = ingredientes,
            UsuarioEmail = User.Identity?.Name,
            FechaUtc = DateTime.UtcNow
        };

        if (!_mongo.IsConfigured)
        {
            TempData["Error"] = "MongoDB no está configurado. Configure MongoDb:ConnectionString en user-secrets.";
            await CargarLotes(model.LoteProduccionId);
            return View(model);
        }

        try
        {
            await _mongo.FichasTecnicasProduccion.InsertOneAsync(doc);
            TempData["Success"] = "Ficha técnica registrada en MongoDB.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo guardar la ficha técnica en MongoDB.");
            ModelState.AddModelError(string.Empty, "No se pudo guardar la ficha técnica en MongoDB. Verifique la conexión/configuración.");
            await CargarLotes(model.LoteProduccionId);
            return View(model);
        }
    }
    private async Task<List<AlertaMetricaOperativaDoc>> ObtenerAlertasRecientesAsync(bool soloNoResueltas)
    {
        if (!_mongo.IsConfigured) return new List<AlertaMetricaOperativaDoc>();
        try
        {
            var filter = soloNoResueltas
                ? Builders<AlertaMetricaOperativaDoc>.Filter.Eq(x => x.Resuelta, false)
                : Builders<AlertaMetricaOperativaDoc>.Filter.Empty;
            return await _mongo.AlertasMetricasOperativas.Find(filter)
                .SortByDescending(x => x.FechaUtc)
                .Limit(20)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudieron cargar alertas recientes.");
            return new List<AlertaMetricaOperativaDoc>();
        }
    }

    private async Task CargarLotes(int? loteId)
    {
        var lotes = await _sql.LotesProduccion.AsNoTracking()
            .Include(l => l.Receta)
            .OrderByDescending(l => l.FechaUtc)
            .Take(100)
            .ToListAsync();
        ViewBag.Lotes = new SelectList(lotes.Select(l => new
        {
            l.Id,
            Nombre = $"{l.CodigoLote} - {(l.Receta != null ? l.Receta.Nombre : "Receta")} ({l.FechaUtc:yyyy-MM-dd})"
        }), "Id", "Nombre", loteId);
        ViewBag.LotesData = lotes.Select(l => new
        {
            id = l.Id,
            recetaId = l.RecetaId,
            nombreReceta = l.Receta?.Nombre ?? string.Empty,
            codigoLote = l.CodigoLote
        }).ToList();
    }
    private static Dictionary<string, string> ParsearLineas(string? texto)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(texto)) return dict;
        var lineas = texto.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var linea in lineas)
        {
            var sep = linea.IndexOf(':');
            if (sep <= 0) sep = linea.IndexOf('=');
            if (sep > 0)
            {
                var k = linea[..sep].Trim();
                var v = linea[(sep + 1)..].Trim();
                if (!string.IsNullOrWhiteSpace(k)) dict[k] = v;
            }
            else
            {
                dict[$"Parametro{dict.Count + 1}"] = linea.Trim();
            }
        }
        return dict;
    }
}

public class AnaliticaNoSqlViewModel
{
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public bool SoloNoResueltas { get; set; }
    public bool MongoConfigurado { get; set; }
    public IReadOnlyList<AuditoriaUsuarioEntidadDto> Auditoria { get; set; } = Array.Empty<AuditoriaUsuarioEntidadDto>();
    public IReadOnlyList<TopProductoSnapshotDto> TopProductos { get; set; } = Array.Empty<TopProductoSnapshotDto>();
    public IReadOnlyList<ResumenAlertaDto> ResumenAlertas { get; set; } = Array.Empty<ResumenAlertaDto>();
    public IReadOnlyList<ControlCalidadRecetaDto> ControlCalidad { get; set; } = Array.Empty<ControlCalidadRecetaDto>();
    public List<AlertaMetricaOperativaDoc> AlertasRecientes { get; set; } = new();
    public List<SelectListItem> LotesDisponibles { get; set; } = new();
}

public class CrearFichaTecnicaViewModel
{
    public int? LoteProduccionId { get; set; }
    public int RecetaId { get; set; }
    public string NombreReceta { get; set; } = string.Empty;
    public string? CodigoLote { get; set; }

    // Texto libre: una línea por parámetro "Clave: Valor"
    public string? ParametrosProcesoTexto { get; set; }
    public string? IngredientesAdicionalesTexto { get; set; }

    // Control de calidad
    public string? Color { get; set; }
    public string? Textura { get; set; }
    public string? Olor { get; set; }
    public bool Aprobado { get; set; }
    public string? ObservacionesCalidad { get; set; }
}


