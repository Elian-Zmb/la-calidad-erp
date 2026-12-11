namespace LaCalidad.Web.Services.Mongo;

public record AuditoriaUsuarioEntidadDto(string UsuarioEmail, string Entidad, int TotalAcciones);
public record TopProductoSnapshotDto(string Descripcion, decimal CantidadTotal, decimal IngresoTotal);
public record ResumenAlertaDto(string TipoAlerta, string Severidad, int Total, decimal PromedioValorDetectado);
public record ControlCalidadRecetaDto(string NombreReceta, int TotalFichas, int Aprobadas, double TasaAprobacion);

public interface IMongoAnalyticsService
{
    Task<IReadOnlyList<AuditoriaUsuarioEntidadDto>> ObtenerActividadAuditoriaAsync(DateTime? desdeUtc, DateTime? hastaUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TopProductoSnapshotDto>> ObtenerTopProductosDesdeSnapshotsAsync(int top = 10, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ResumenAlertaDto>> ObtenerResumenAlertasOperativasAsync(bool soloNoResueltas = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ControlCalidadRecetaDto>> ObtenerControlCalidadRecetasAsync(CancellationToken cancellationToken = default);
}
