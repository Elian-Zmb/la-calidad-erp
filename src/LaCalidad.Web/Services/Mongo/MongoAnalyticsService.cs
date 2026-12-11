using LaCalidad.Web.Data;
using LaCalidad.Web.Models.Mongo;
using MongoDB.Bson;
using MongoDB.Driver;

namespace LaCalidad.Web.Services.Mongo;

public class MongoAnalyticsService : IMongoAnalyticsService
{
    private readonly MongoDbContext _mongo;
    private readonly ILogger<MongoAnalyticsService> _logger;

    public MongoAnalyticsService(MongoDbContext mongo, ILogger<MongoAnalyticsService> logger)
    {
        _mongo = mongo;
        _logger = logger;
    }

    public async Task<IReadOnlyList<AuditoriaUsuarioEntidadDto>> ObtenerActividadAuditoriaAsync(DateTime? desdeUtc, DateTime? hastaUtc, CancellationToken cancellationToken = default)
    {
        if (!_mongo.IsConfigured) return Array.Empty<AuditoriaUsuarioEntidadDto>();
        try
        {
            var match = Builders<LogAuditoriaDoc>.Filter.Empty;
            if (desdeUtc.HasValue)
                match &= Builders<LogAuditoriaDoc>.Filter.Gte(x => x.FechaUtc, DateTime.SpecifyKind(desdeUtc.Value, DateTimeKind.Utc));
            if (hastaUtc.HasValue)
                match &= Builders<LogAuditoriaDoc>.Filter.Lte(x => x.FechaUtc, DateTime.SpecifyKind(hastaUtc.Value, DateTimeKind.Utc));

            var pipeline = _mongo.LogsAuditoria.Aggregate()
                .Match(match)
                .Group(x => new { x.UsuarioEmail, x.Entidad }, g => new
                {
                    g.Key.UsuarioEmail,
                    g.Key.Entidad,
                    TotalAcciones = g.Count()
                })
                .SortByDescending(x => x.TotalAcciones);

            var data = await pipeline.ToListAsync(cancellationToken);
            return data.Select(x => new AuditoriaUsuarioEntidadDto(x.UsuarioEmail ?? "(sin usuario)", x.Entidad, x.TotalAcciones)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo ejecutar aggregation de auditoría.");
            return Array.Empty<AuditoriaUsuarioEntidadDto>();
        }
    }

    public async Task<IReadOnlyList<TopProductoSnapshotDto>> ObtenerTopProductosDesdeSnapshotsAsync(int top = 10, CancellationToken cancellationToken = default)
    {
        if (!_mongo.IsConfigured) return Array.Empty<TopProductoSnapshotDto>();
        try
        {
            var pipeline = _mongo.SnapshotsComprobantes.Aggregate()
                .Unwind<SnapshotComprobanteDoc, SnapshotDetalleUnwind>(x => x.Detalles)
                .Group(x => x.Detalles.Descripcion, g => new
                {
                    Descripcion = g.Key,
                    CantidadTotal = g.Sum(x => x.Detalles.Cantidad),
                    IngresoTotal = g.Sum(x => x.Detalles.Subtotal)
                })
                .SortByDescending(x => x.IngresoTotal)
                .Limit(top);

            var data = await pipeline.ToListAsync(cancellationToken);
            return data.Select(x => new TopProductoSnapshotDto(x.Descripcion ?? "(sin descripción)", x.CantidadTotal, x.IngresoTotal)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo ejecutar aggregation de top productos.");
            return Array.Empty<TopProductoSnapshotDto>();
        }
    }

    public async Task<IReadOnlyList<ResumenAlertaDto>> ObtenerResumenAlertasOperativasAsync(bool soloNoResueltas = false, CancellationToken cancellationToken = default)
    {
        if (!_mongo.IsConfigured) return Array.Empty<ResumenAlertaDto>();
        try
        {
            var match = soloNoResueltas
                ? Builders<AlertaMetricaOperativaDoc>.Filter.Eq(x => x.Resuelta, false)
                : Builders<AlertaMetricaOperativaDoc>.Filter.Empty;

            var pipeline = _mongo.AlertasMetricasOperativas.Aggregate()
                .Match(match)
                .Group(x => new { x.TipoAlerta, x.Severidad }, g => new
                {
                    g.Key.TipoAlerta,
                    g.Key.Severidad,
                    Total = g.Count(),
                    PromedioValorDetectado = g.Average(x => x.ValorDetectado)
                })
                .SortByDescending(x => x.Total);

            var data = await pipeline.ToListAsync(cancellationToken);
            return data.Select(x => new ResumenAlertaDto(x.TipoAlerta, x.Severidad, x.Total, x.PromedioValorDetectado)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo ejecutar aggregation de alertas.");
            return Array.Empty<ResumenAlertaDto>();
        }
    }

    public async Task<IReadOnlyList<ControlCalidadRecetaDto>> ObtenerControlCalidadRecetasAsync(CancellationToken cancellationToken = default)
    {
        if (!_mongo.IsConfigured) return Array.Empty<ControlCalidadRecetaDto>();
        try
        {
            var group = new BsonDocument("", new BsonDocument
            {
                { "_id", "" },
                { "TotalFichas", new BsonDocument("", 1) },
                { "Aprobadas", new BsonDocument("", new BsonDocument("", new BsonArray { ".Aprobado", 1, 0 })) }
            });
            var sort = new BsonDocument("", new BsonDocument("TotalFichas", -1));

            var data = await _mongo.FichasTecnicasProduccion.Aggregate()
                .AppendStage<BsonDocument>(group)
                .AppendStage<BsonDocument>(sort)
                .ToListAsync(cancellationToken);

            return data.Select(x => new ControlCalidadRecetaDto(
                x.GetValue("_id", BsonNull.Value).IsBsonNull ? "(sin receta)" : x["_id"].AsString,
                x["TotalFichas"].ToInt32(),
                x["Aprobadas"].ToInt32(),
                x["TotalFichas"].ToInt32() == 0 ? 0 : (double)x["Aprobadas"].ToInt32() * 100.0 / x["TotalFichas"].ToInt32()
            )).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo ejecutar aggregation de control de calidad.");
            return Array.Empty<ControlCalidadRecetaDto>();
        }
    }

    // Tipo auxiliar para $unwind de Detalles
    [MongoDB.Bson.Serialization.Attributes.BsonIgnoreExtraElements]
    private sealed class SnapshotDetalleUnwind
    {
        public SnapshotDetalleDoc Detalles { get; set; } = new();
    }
}




