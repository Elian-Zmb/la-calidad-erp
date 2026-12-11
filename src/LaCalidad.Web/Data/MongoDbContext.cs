using LaCalidad.Web.Models.Mongo;
using LaCalidad.Web.Options;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace LaCalidad.Web.Data;

public class MongoDbContext
{
    private readonly ILogger<MongoDbContext> _logger;
    public bool IsConfigured { get; }
    public IMongoDatabase? Database { get; }

    public IMongoCollection<LogAuditoriaDoc> LogsAuditoria => GetCollection<LogAuditoriaDoc>("LogsAuditoria");
    public IMongoCollection<FichaTecnicaProduccionDoc> FichasTecnicasProduccion => GetCollection<FichaTecnicaProduccionDoc>("FichasTecnicasProduccion");
    public IMongoCollection<SnapshotComprobanteDoc> SnapshotsComprobantes => GetCollection<SnapshotComprobanteDoc>("SnapshotsComprobantes");
    public IMongoCollection<AlertaMetricaOperativaDoc> AlertasMetricasOperativas => GetCollection<AlertaMetricaOperativaDoc>("AlertasMetricasOperativas");

    public MongoDbContext(IOptions<MongoDbSettings> options, IMongoClient client, ILogger<MongoDbContext> logger)
    {
        _logger = logger;
        var settings = options.Value;
        IsConfigured = !string.IsNullOrWhiteSpace(settings.ConnectionString);
        if (IsConfigured)
        {
            Database = client.GetDatabase(settings.DatabaseName);
        }
    }

    private IMongoCollection<T> GetCollection<T>(string name)
    {
        if (Database is null)
            throw new InvalidOperationException("MongoDB no está configurado. Defina MongoDb:ConnectionString.");
        return Database.GetCollection<T>(name);
    }

    public async Task EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        if (!IsConfigured || Database is null)
        {
            _logger.LogWarning("MongoDB no configurado: se omite creación de índices.");
            return;
        }

        try
        {
            await LogsAuditoria.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<LogAuditoriaDoc>(Builders<LogAuditoriaDoc>.IndexKeys.Descending(x => x.FechaUtc)),
                new CreateIndexModel<LogAuditoriaDoc>(Builders<LogAuditoriaDoc>.IndexKeys.Ascending(x => x.EntidadId)),
                new CreateIndexModel<LogAuditoriaDoc>(Builders<LogAuditoriaDoc>.IndexKeys.Ascending(x => x.SucursalId)),
                new CreateIndexModel<LogAuditoriaDoc>(Builders<LogAuditoriaDoc>.IndexKeys.Ascending(x => x.Entidad).Ascending(x => x.EntidadId)),
            }, cancellationToken);

            await FichasTecnicasProduccion.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<FichaTecnicaProduccionDoc>(Builders<FichaTecnicaProduccionDoc>.IndexKeys.Descending(x => x.FechaUtc)),
                new CreateIndexModel<FichaTecnicaProduccionDoc>(Builders<FichaTecnicaProduccionDoc>.IndexKeys.Ascending(x => x.RecetaId)),
                new CreateIndexModel<FichaTecnicaProduccionDoc>(Builders<FichaTecnicaProduccionDoc>.IndexKeys.Ascending(x => x.LoteProduccionId)),
            }, cancellationToken);

            await SnapshotsComprobantes.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<SnapshotComprobanteDoc>(Builders<SnapshotComprobanteDoc>.IndexKeys.Descending(x => x.FechaUtc)),
                new CreateIndexModel<SnapshotComprobanteDoc>(Builders<SnapshotComprobanteDoc>.IndexKeys.Ascending(x => x.VentaId)),
                new CreateIndexModel<SnapshotComprobanteDoc>(Builders<SnapshotComprobanteDoc>.IndexKeys.Ascending(x => x.SucursalId)),
            }, cancellationToken);

            await AlertasMetricasOperativas.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<AlertaMetricaOperativaDoc>(Builders<AlertaMetricaOperativaDoc>.IndexKeys.Descending(x => x.FechaUtc)),
                new CreateIndexModel<AlertaMetricaOperativaDoc>(Builders<AlertaMetricaOperativaDoc>.IndexKeys.Ascending(x => x.SucursalId)),
                new CreateIndexModel<AlertaMetricaOperativaDoc>(Builders<AlertaMetricaOperativaDoc>.IndexKeys.Ascending(x => x.EntidadId)),
                new CreateIndexModel<AlertaMetricaOperativaDoc>(Builders<AlertaMetricaOperativaDoc>.IndexKeys.Ascending(x => x.TipoAlerta).Ascending(x => x.Resuelta)),
            }, cancellationToken);

            _logger.LogInformation("Índices de MongoDB verificados/creados.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudieron crear/verificar índices de MongoDB. La aplicación continuará.");
        }
    }
}
