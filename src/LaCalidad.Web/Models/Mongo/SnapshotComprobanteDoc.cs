using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LaCalidad.Web.Models.Mongo;

public class SnapshotComprobanteDoc
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int VentaId { get; set; }
    public string NumeroComprobante { get; set; } = string.Empty;
    public int SucursalId { get; set; }
    public string SucursalNombre { get; set; } = string.Empty;
    public int ClienteId { get; set; }
    public string ClienteNombre { get; set; } = string.Empty;
    public string ClienteIdentificacion { get; set; } = string.Empty;
    public string TipoCliente { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal Total { get; set; }

    public string? UsuarioEmail { get; set; }
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;

    public List<SnapshotDetalleDoc> Detalles { get; set; } = new();
}

public class SnapshotDetalleDoc
{
    public int? ProductoId { get; set; }
    public string Descripcion { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal Cantidad { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal PrecioUnitario { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal Subtotal { get; set; }
}
