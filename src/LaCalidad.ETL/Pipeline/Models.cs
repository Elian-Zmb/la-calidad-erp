namespace LaCalidad.ETL.Pipeline;

public sealed record ProductoSource(int ProductoId, string Codigo, string Nombre, string Categoria, string UnidadMedida, bool EsDerivado, decimal PrecioMinorista, decimal PrecioMayorista);
public sealed record VentaDetalleSource(int VentaId, DateTime FechaUtc, int SucursalId, int? ProductoId, string? DescripcionServicio, decimal Cantidad, decimal Subtotal);
public sealed record DesposteSource(int DesposteId, DateTime FechaUtc, int SucursalId, int ProductoOrigenId, decimal PesoOrigen, decimal PesoMerma, decimal PesoObtenidoTotal);

public sealed record LogAuditoriaSource(DateTime FechaUtc, int SucursalId);
public sealed record AlertaSource(DateTime FechaUtc, int SucursalId, string Severidad);
public sealed record FichaCalidadSource(DateTime FechaUtc, int? SucursalId, bool Aprobado, int? LoteProduccionId);

public sealed record DimTiempoRow(DateOnly Fecha, int Anio, int Mes, int Dia, int DiaSemana, bool EsFinSemana);
public sealed record DimProductoRow(int ProductoId, string Codigo, string Nombre, string Categoria, string UnidadMedida, bool EsDerivado, decimal PrecioMinorista, decimal PrecioMayorista, DateTime ActualizadoUtc);
public sealed record FactVentaDiariaRow(DateOnly Fecha, int SucursalId, int ProductoId, string DescripcionItem, decimal CantidadVendida, decimal TotalIngresos, int CantidadTickets);
public sealed record FactDesposteRendimientoRow(int DesposteId, DateOnly Fecha, int SucursalId, int ProductoOrigenId, decimal PesoOrigen, decimal PesoObtenidoTotal, decimal PesoMerma, decimal PorcentajeMerma, decimal PorcentajeRendimiento);
public sealed record FactCalidadOperativaRow(DateOnly Fecha, int SucursalId, int TotalLogsAuditoria, int TotalAlertas, int AlertasCriticas, int FichasCalidadTotal, int FichasCalidadAprobadas, decimal TasaAprobacion);

public sealed class ExtractionResult
{
    public List<ProductoSource> Productos { get; } = new();
    public List<VentaDetalleSource> VentasDetalles { get; } = new();
    public List<DesposteSource> Despostes { get; } = new();
    public List<LogAuditoriaSource> LogsAuditoria { get; } = new();
    public List<AlertaSource> Alertas { get; } = new();
    public List<FichaCalidadSource> FichasCalidad { get; } = new();
    public int RegistrosExtraidosPg => Productos.Count + VentasDetalles.Count + Despostes.Count;
    public int RegistrosExtraidosMongo => LogsAuditoria.Count + Alertas.Count + FichasCalidad.Count;
    public List<string> Observaciones { get; } = new();
    public bool MongoDisponible { get; set; }
}

public sealed class TransformResult
{
    public List<DimTiempoRow> DimTiempo { get; } = new();
    public List<DimProductoRow> DimProducto { get; } = new();
    public List<FactVentaDiariaRow> FactVentasDiarias { get; } = new();
    public List<FactDesposteRendimientoRow> FactDesposteRendimiento { get; } = new();
    public List<FactCalidadOperativaRow> FactCalidadOperativa { get; } = new();
    public int RegistrosDescartadosCalidad { get; set; }
    public List<string> Observaciones { get; } = new();
    public int RegistrosTransformados => DimTiempo.Count + DimProducto.Count + FactVentasDiarias.Count + FactDesposteRendimiento.Count + FactCalidadOperativa.Count;
}

