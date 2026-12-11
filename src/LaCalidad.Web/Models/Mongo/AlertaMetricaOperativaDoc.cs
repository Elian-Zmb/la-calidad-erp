using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LaCalidad.Web.Models.Mongo;

public class AlertaMetricaOperativaDoc
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int SucursalId { get; set; }
    public string TipoAlerta { get; set; } = string.Empty; // StockBajo, MermaAlta, VentaAlta
    public string Severidad { get; set; } = string.Empty; // Info, Warning, Critical
    public string EntidadOrigen { get; set; } = string.Empty; // Inventario, Desposte, Venta
    public int EntidadId { get; set; }
    public string Mensaje { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal ValorDetectado { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal UmbralEsperado { get; set; }

    public bool Resuelta { get; set; }
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
}
