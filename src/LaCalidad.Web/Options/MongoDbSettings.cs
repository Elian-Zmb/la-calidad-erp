namespace LaCalidad.Web.Options;

public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = "la_calidad_nosql";
}
