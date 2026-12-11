using MongoDB.Bson;
using MongoDB.Driver;

namespace LaCalidad.ETL.Pipeline;

public static class MongoExtractor
{
    public static async Task ExtractAsync(string? connectionString, string databaseName, ExtractionResult result, IReadOnlyDictionary<int, int> loteSucursalLookup, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            result.Observaciones.Add("MongoDB no configurado (ConnectionString vacía). Se omite extracción NoSQL.");
            result.MongoDisponible = false;
            return;
        }

        try
        {
            var client = new MongoClient(connectionString);
            var db = client.GetDatabase(string.IsNullOrWhiteSpace(databaseName) ? "la_calidad_nosql" : databaseName);

            // Ping rápido
            await db.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: ct);
            result.MongoDisponible = true;

            var logs = db.GetCollection<BsonDocument>("LogsAuditoria");
            using (var cursor = await logs.FindAsync(FilterDefinition<BsonDocument>.Empty, cancellationToken: ct))
            {
                while (await cursor.MoveNextAsync(ct))
                {
                    foreach (var doc in cursor.Current)
                    {
                        result.LogsAuditoria.Add(new LogAuditoriaSource(
                            GetDateTimeUtc(doc, "FechaUtc"),
                            GetInt(doc, "SucursalId")));
                    }
                }
            }

            var alertas = db.GetCollection<BsonDocument>("AlertasMetricasOperativas");
            using (var cursor = await alertas.FindAsync(FilterDefinition<BsonDocument>.Empty, cancellationToken: ct))
            {
                while (await cursor.MoveNextAsync(ct))
                {
                    foreach (var doc in cursor.Current)
                    {
                        result.Alertas.Add(new AlertaSource(
                            GetDateTimeUtc(doc, "FechaUtc"),
                            GetInt(doc, "SucursalId"),
                            GetString(doc, "Severidad")));
                    }
                }
            }

            var fichas = db.GetCollection<BsonDocument>("FichasTecnicasProduccion");
            using (var cursor = await fichas.FindAsync(FilterDefinition<BsonDocument>.Empty, cancellationToken: ct))
            {
                while (await cursor.MoveNextAsync(ct))
                {
                    foreach (var doc in cursor.Current)
                    {
                        int? loteId = doc.TryGetValue("LoteProduccionId", out var loteVal) && !loteVal.IsBsonNull ? GetInt(doc, "LoteProduccionId") : null;
                        int? sucursalId = null;
                        if (loteId.HasValue && loteSucursalLookup.TryGetValue(loteId.Value, out var sId))
                            sucursalId = sId;
                        // Si la ficha no tiene lote/sucursal resoluble, se usa 0 para no perder el dato de calidad.
                        var aprobado = doc.TryGetValue("ControlCalidad", out var cc) && cc.IsBsonDocument && cc.AsBsonDocument.TryGetValue("Aprobado", out var ap) && ap.IsBoolean && ap.AsBoolean;
                        result.FichasCalidad.Add(new FichaCalidadSource(
                            GetDateTimeUtc(doc, "FechaUtc"),
                            sucursalId ?? 0,
                            aprobado,
                            loteId));
                    }
                }
            }
        }
        catch (Exception ex)
        {
            result.MongoDisponible = false;
            result.Observaciones.Add($"MongoDB no disponible o error de extracción: {ex.Message}. Se continúa con datos PostgreSQL.");
        }
    }

    private static DateTime GetDateTimeUtc(BsonDocument doc, string field)
    {
        if (!doc.TryGetValue(field, out var val) || val.IsBsonNull) return DateTime.UtcNow;
        if (val.IsValidDateTime) return DateTime.SpecifyKind(val.ToUniversalTime(), DateTimeKind.Utc);
        return DateTime.UtcNow;
    }

    private static int GetInt(BsonDocument doc, string field)
    {
        if (!doc.TryGetValue(field, out var val) || val.IsBsonNull) return 0;
        return val.BsonType switch
        {
            BsonType.Int32 => val.AsInt32,
            BsonType.Int64 => (int)val.AsInt64,
            BsonType.Double => (int)val.AsDouble,
            BsonType.Decimal128 => (int)MongoDB.Bson.Decimal128.ToDecimal(val.AsDecimal128),
            _ => int.TryParse(val.ToString(), out var n) ? n : 0
        };
    }

    private static string GetString(BsonDocument doc, string field)
    {
        if (!doc.TryGetValue(field, out var val) || val.IsBsonNull) return string.Empty;
        return val.ToString() ?? string.Empty;
    }
}

