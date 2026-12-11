using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace LaCalidad.Web.Models.Mongo;

public class FichaTecnicaProduccionDoc
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int RecetaId { get; set; }
    public int? LoteProduccionId { get; set; }
    public string NombreReceta { get; set; } = string.Empty;
    public string? CodigoLote { get; set; }

    public Dictionary<string, string> ParametrosProceso { get; set; } = new();
    public ControlCalidadEmbebido ControlCalidad { get; set; } = new();
    public List<string> IngredientesAdicionales { get; set; } = new();

    public string? UsuarioEmail { get; set; }
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
}

public class ControlCalidadEmbebido
{
    public string? Color { get; set; }
    public string? Textura { get; set; }
    public string? Olor { get; set; }
    public bool Aprobado { get; set; }
    public string? Observaciones { get; set; }
}
