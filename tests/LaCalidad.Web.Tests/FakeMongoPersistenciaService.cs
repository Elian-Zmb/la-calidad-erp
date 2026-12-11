using LaCalidad.Web.Models.Mongo;
using LaCalidad.Web.Services.Mongo;

namespace LaCalidad.Web.Tests;

internal sealed class FakeMongoPersistenciaService : IMongoPersistenciaService
{
    public List<LogAuditoriaDoc> Logs { get; } = new();
    public List<SnapshotComprobanteDoc> Snapshots { get; } = new();
    public List<AlertaMetricaOperativaDoc> Alertas { get; } = new();
    public List<FichaTecnicaProduccionDoc> Fichas { get; } = new();

    public Task RegistrarLogAsync(LogAuditoriaDoc log, CancellationToken cancellationToken = default)
    { Logs.Add(log); return Task.CompletedTask; }

    public Task RegistrarSnapshotVentaAsync(SnapshotComprobanteDoc snapshot, CancellationToken cancellationToken = default)
    { Snapshots.Add(snapshot); return Task.CompletedTask; }

    public Task RegistrarAlertaAsync(AlertaMetricaOperativaDoc alerta, CancellationToken cancellationToken = default)
    { Alertas.Add(alerta); return Task.CompletedTask; }

    public Task RegistrarFichaTecnicaAsync(FichaTecnicaProduccionDoc ficha, CancellationToken cancellationToken = default)
    { Fichas.Add(ficha); return Task.CompletedTask; }
}
