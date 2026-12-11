using LaCalidad.Web.Data;
using LaCalidad.Web.Models.Mongo;

namespace LaCalidad.Web.Services.Mongo;

public class MongoPersistenciaService : IMongoPersistenciaService
{
    private readonly MongoDbContext _mongo;
    private readonly ILogger<MongoPersistenciaService> _logger;

    public MongoPersistenciaService(MongoDbContext mongo, ILogger<MongoPersistenciaService> logger)
    {
        _mongo = mongo;
        _logger = logger;
    }

    public Task RegistrarLogAsync(LogAuditoriaDoc log, CancellationToken cancellationToken = default)
        => EjecutarSeguroAsync(() => _mongo.LogsAuditoria.InsertOneAsync(log, cancellationToken: cancellationToken),
            "log de auditoría");

    public Task RegistrarSnapshotVentaAsync(SnapshotComprobanteDoc snapshot, CancellationToken cancellationToken = default)
        => EjecutarSeguroAsync(() => _mongo.SnapshotsComprobantes.InsertOneAsync(snapshot, cancellationToken: cancellationToken),
            "snapshot de comprobante");

    public Task RegistrarAlertaAsync(AlertaMetricaOperativaDoc alerta, CancellationToken cancellationToken = default)
        => EjecutarSeguroAsync(() => _mongo.AlertasMetricasOperativas.InsertOneAsync(alerta, cancellationToken: cancellationToken),
            "alerta operativa");

    public Task RegistrarFichaTecnicaAsync(FichaTecnicaProduccionDoc ficha, CancellationToken cancellationToken = default)
        => EjecutarSeguroAsync(() => _mongo.FichasTecnicasProduccion.InsertOneAsync(ficha, cancellationToken: cancellationToken),
            "ficha técnica de producción");

    private async Task EjecutarSeguroAsync(Func<Task> accion, string nombreOperacion)
    {
        if (!_mongo.IsConfigured)
        {
            _logger.LogWarning("MongoDB no configurado. Se omite persistencia NoSQL ({Operacion}).", nombreOperacion);
            return;
        }

        try
        {
            await accion();
        }
        catch (Exception ex)
        {
            // Resiliente: no tumbar la operación transaccional de PostgreSQL.
            _logger.LogWarning(ex, "No se pudo persistir en MongoDB ({Operacion}). La transacción SQL ya fue confirmada.", nombreOperacion);
        }
    }
}
