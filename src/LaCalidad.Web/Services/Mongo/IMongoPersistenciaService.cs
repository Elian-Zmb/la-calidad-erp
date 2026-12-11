using LaCalidad.Web.Models.Mongo;

namespace LaCalidad.Web.Services.Mongo;

public interface IMongoPersistenciaService
{
    Task RegistrarLogAsync(LogAuditoriaDoc log, CancellationToken cancellationToken = default);
    Task RegistrarSnapshotVentaAsync(SnapshotComprobanteDoc snapshot, CancellationToken cancellationToken = default);
    Task RegistrarAlertaAsync(AlertaMetricaOperativaDoc alerta, CancellationToken cancellationToken = default);
    Task RegistrarFichaTecnicaAsync(FichaTecnicaProduccionDoc ficha, CancellationToken cancellationToken = default);
}
