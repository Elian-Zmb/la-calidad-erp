using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using LaCalidad.ETL.Pipeline;
using LaCalidad.ETL.Sql;

namespace LaCalidad.ETL;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        var sw = Stopwatch.StartNew();
        var ejecucionUtc = DateTime.UtcNow;
        var observaciones = new List<string>();
        var estado = "Exitoso";
        int extraidosPg = 0;
        int extraidosMongo = 0;
        int descartados = 0;
        int cargados = 0;
        string? pgConnection = null;

        try
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                .AddUserSecrets(typeof(Program).Assembly, optional: true)
                .AddEnvironmentVariables()
                .Build();

            pgConnection = config.GetConnectionString("DefaultConnection");
            var mongoConnection = config["MongoDb:ConnectionString"];
            var mongoDbName = config["MongoDb:DatabaseName"] ?? "la_calidad_nosql";

            if (string.IsNullOrWhiteSpace(pgConnection))
            {
                Console.Error.WriteLine("ERROR: No se configuró ConnectionStrings:DefaultConnection. Configure user-secrets para LaCalidad.ETL.");
                return 1;
            }

            Console.WriteLine("LaCalidad.ETL - Inicio de ejecución");
            Console.WriteLine($"UTC: {ejecucionUtc:yyyy-MM-dd HH:mm:ss}Z");

            Console.WriteLine("[1/4] Asegurando esquema analytics en PostgreSQL...");
            await AnalyticsSchemaInitializer.EnsureSchemaAsync(pgConnection);
            Console.WriteLine("      Esquema analytics listo.");

            var extraction = new ExtractionResult();

            Console.WriteLine("[2/4] Extrayendo datos de PostgreSQL...");
            await PostgresExtractor.ExtractAsync(pgConnection, extraction);
            extraidosPg = extraction.RegistrosExtraidosPg;
            Console.WriteLine($"      PG extraídos: productos={extraction.Productos.Count}, detallesVenta={extraction.VentasDetalles.Count}, despostes={extraction.Despostes.Count} (total={extraidosPg})");

            var loteSucursalLookup = await LoadLoteSucursalLookupAsync(pgConnection);

            Console.WriteLine("[3/4] Extrayendo datos de MongoDB...");
            await MongoExtractor.ExtractAsync(mongoConnection, mongoDbName, extraction, loteSucursalLookup);
            extraidosMongo = extraction.RegistrosExtraidosMongo;
            if (extraction.MongoDisponible)
                Console.WriteLine($"      Mongo extraídos: logs={extraction.LogsAuditoria.Count}, alertas={extraction.Alertas.Count}, fichas={extraction.FichasCalidad.Count} (total={extraidosMongo})");
            else
                Console.WriteLine("      Mongo no disponible/configurado: se continúa con datos PostgreSQL (estado Parcial).");

            observaciones.AddRange(extraction.Observaciones);
            if (!extraction.MongoDisponible)
                estado = "Parcial";

            Console.WriteLine("[4/4] Transformando y cargando (UPSERT idempotente)...");
            var transformed = DataQualityTransformer.Transform(extraction);
            descartados = transformed.RegistrosDescartadosCalidad;
            observaciones.AddRange(transformed.Observaciones);

            cargados = await AnalyticsLoader.LoadAsync(pgConnection, transformed);

            if (descartados > 0 && estado == "Exitoso")
                observaciones.Add($"Se descartaron {descartados} registros por reglas de calidad de datos.");

            sw.Stop();
            var log = new EtlExecutionLog(
                ejecucionUtc,
                estado,
                extraidosPg,
                extraidosMongo,
                descartados,
                cargados,
                sw.ElapsedMilliseconds,
                observaciones.Count == 0 ? null : string.Join(" | ", observaciones));

            await AnalyticsLoader.RegistrarEjecucionAsync(pgConnection, log);
            AnalyticsLoader.ImprimirResumen(log);
            Console.WriteLine("ETL finalizado. Ejecución registrada en analytics.etl_ejecuciones_log.");
            return 0;
        }
        catch (Exception ex)
        {
            sw.Stop();
            estado = "Fallido";
            observaciones.Add($"Error: {ex.Message}");
            Console.Error.WriteLine($"ERROR ETL: {ex}");

            if (!string.IsNullOrWhiteSpace(pgConnection))
            {
                try
                {
                    var log = new EtlExecutionLog(
                        ejecucionUtc,
                        estado,
                        extraidosPg,
                        extraidosMongo,
                        descartados,
                        cargados,
                        sw.ElapsedMilliseconds,
                        string.Join(" | ", observaciones));
                    await AnalyticsLoader.RegistrarEjecucionAsync(pgConnection, log);
                    AnalyticsLoader.ImprimirResumen(log);
                    Console.Error.WriteLine("Se registró la ejecución fallida en analytics.etl_ejecuciones_log.");
                }
                catch (Exception logEx)
                {
                    Console.Error.WriteLine($"No se pudo registrar la ejecución fallida: {logEx.Message}");
                }
            }

            return 2;
        }
    }

    private static async Task<Dictionary<int, int>> LoadLoteSucursalLookupAsync(string connectionString)
    {
        var lookup = new Dictionary<int, int>();
        try
        {
            await using var conn = new Npgsql.NpgsqlConnection(connectionString);
            await conn.OpenAsync();
            const string sql = @"SELECT ""Id"", ""SucursalId"" FROM ""LotesProduccion"";";
            await using var cmd = new Npgsql.NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lookup[reader.GetInt32(0)] = reader.GetInt32(1);
            }
        }
        catch
        {
            // lookup opcional; no bloquea ETL
        }
        return lookup;
    }
}
