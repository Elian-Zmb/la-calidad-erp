using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LaCalidad.Web.Models.Mongo;

public class LogAuditoriaDoc
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Entidad { get; set; } = string.Empty; // Venta, Compra, Desposte, LoteProduccion, Producto
    public int EntidadId { get; set; } // ID PostgreSQL
    public string Accion { get; set; } = string.Empty; // Crear, Editar, Anular
    public int SucursalId { get; set; }
    public string? UsuarioEmail { get; set; }
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
    public string Resumen { get; set; } = string.Empty;
    public Dictionary<string, string> Metadatos { get; set; } = new();
}
