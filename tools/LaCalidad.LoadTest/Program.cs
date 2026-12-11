using System.Diagnostics;
using System.Globalization;
using LaCalidad.Web.Data;
using LaCalidad.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using NpgsqlTypes;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .AddUserSecrets(System.Reflection.Assembly.GetExecutingAssembly(), optional: true)
    .AddEnvironmentVariables()
    .Build();

var connectionString = config.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("ERROR: No se encontró ConnectionStrings:DefaultConnection. Configure user-secrets o appsettings.json.");
    return 1;
}

var argsList = args.ToList();
bool doSeed = argsList.Contains("--seed");
bool doBenchmark = argsList.Contains("--benchmark");
bool doCleanup = argsList.Contains("--cleanup");
int movimientosCount = GetIntArg(argsList, "--movimientos", 1_000_000);
int ventasCount = GetIntArg(argsList, "--ventas", 100_000);
int detallesCount = ventasCount * 2; // 200k por defecto cuando ventas=100k

if (!doSeed && !doBenchmark && !doCleanup)
{
    PrintUsage();
    return 1;
}

if (doSeed)
{
    await RunSeedAsync(connectionString, movimientosCount, ventasCount, detallesCount);
}

if (doBenchmark)
{
    await RunBenchmarkAsync(connectionString);
}

if (doCleanup)
{
    await RunCleanupAsync(connectionString);
}

Console.WriteLine("Listo.");
return 0;

static void PrintUsage()
{
    Console.WriteLine("LaCalidad.LoadTest - carga masiva y benchmark");
    Console.WriteLine();
    Console.WriteLine("Uso:");
    Console.WriteLine("  dotnet run --project tools/LaCalidad.LoadTest/LaCalidad.LoadTest.csproj -- --seed [--movimientos N] [--ventas M]");
    Console.WriteLine("  dotnet run --project tools/LaCalidad.LoadTest/LaCalidad.LoadTest.csproj -- --benchmark");
    Console.WriteLine("  dotnet run --project tools/LaCalidad.LoadTest/LaCalidad.LoadTest.csproj -- --cleanup");
    Console.WriteLine();
    Console.WriteLine("Ejemplos:");
    Console.WriteLine("  --seed --movimientos 1000000 --ventas 100000");
    Console.WriteLine("  --benchmark");
    Console.WriteLine("  --cleanup");
}

static int GetIntArg(List<string> argsList, string name, int defaultValue)
{
    var idx = argsList.IndexOf(name);
    if (idx >= 0 && idx + 1 < argsList.Count && int.TryParse(argsList[idx + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v > 0)
        return v;
    return defaultValue;
}

static DbContextOptions<ApplicationDbContext> BuildEfOptions(string connectionString)
{
    var builder = new DbContextOptionsBuilder<ApplicationDbContext>();
    builder.UseNpgsql(connectionString);
    builder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
    return builder.Options;
}

static async Task RunSeedAsync(string connectionString, int movimientosCount, int ventasCount, int detallesCount)
{
    Console.WriteLine("=== SEED (COPY BINARY) ===");
    Console.WriteLine($"Objetivo: {movimientosCount:N0} MovimientosInventario + {ventasCount:N0} Ventas + {detallesCount:N0} DetallesVenta (total {(movimientosCount + ventasCount + detallesCount):N0}).");

    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();

    var sucursales = await LoadIdsAsync(conn, "SELECT \"Id\" FROM \"Sucursales\" ORDER BY \"Id\"");
    var productos = await LoadIdsAsync(conn, "SELECT \"Id\" FROM \"Productos\" ORDER BY \"Id\"");
    var clientes = await LoadIdsAsync(conn, "SELECT \"Id\" FROM \"Clientes\" ORDER BY \"Id\"");

    if (sucursales.Count == 0 || productos.Count == 0 || clientes.Count == 0)
    {
        Console.Error.WriteLine("ERROR: Se requieren sucursales, productos y clientes existentes en la BD.");
        Console.Error.WriteLine($"  Sucursales: {sucursales.Count}, Productos: {productos.Count}, Clientes: {clientes.Count}");
        return;
    }

    Console.WriteLine($"Datos base: {sucursales.Count} sucursales, {productos.Count} productos, {clientes.Count} clientes.");

    int movIdStart = await NextIdAsync(conn, "\"MovimientosInventario\"");
    int ventaIdStart = await NextIdAsync(conn, "\"Ventas\"");
    int detIdStart = await NextIdAsync(conn, "\"DetallesVenta\"");

    var rng = Random.Shared;
    var now = DateTime.UtcNow;
    var startDate = now.AddDays(-365);

    // 1) MovimientosInventario
    Console.WriteLine($"Insertando {movimientosCount:N0} movimientos (Referencia='LOADTEST-BULK')...");
    var sw = Stopwatch.StartNew();
    await using (var writer = await conn.BeginBinaryImportAsync(
        "COPY \"MovimientosInventario\" (\"Id\",\"SucursalId\",\"ProductoId\",\"TipoBodega\",\"TipoMovimiento\",\"Cantidad\",\"StockAnterior\",\"StockNuevo\",\"Referencia\",\"UsuarioEmail\",\"FechaUtc\") FROM STDIN (FORMAT BINARY)"))
    {
        for (int i = 0; i < movimientosCount; i++)
        {
            var sucursalId = sucursales[rng.Next(sucursales.Count)];
            var productoId = productos[rng.Next(productos.Count)];
            var tipoBodega = rng.Next(0, 3); // 0=Venta,1=Produccion,2=PorTratar (ajusta si enum difiere)
            var esSalida = rng.NextDouble() < 0.45;
            var tipoMovimiento = esSalida ? "Salida" : "Entrada";
            var cantidad = Math.Round((decimal)(rng.NextDouble() * 50 + 0.1), 3);
            var stockAnterior = Math.Round((decimal)(rng.NextDouble() * 500), 3);
            var stockNuevo = esSalida ? Math.Max(0, stockAnterior - cantidad) : stockAnterior + cantidad;
            var fecha = startDate.AddSeconds(rng.Next(0, 365 * 24 * 3600));

            await writer.StartRowAsync();
            await writer.WriteAsync(movIdStart + i, NpgsqlDbType.Integer);
            await writer.WriteAsync(sucursalId, NpgsqlDbType.Integer);
            await writer.WriteAsync(productoId, NpgsqlDbType.Integer);
            await writer.WriteAsync(tipoBodega, NpgsqlDbType.Integer);
            await writer.WriteAsync(tipoMovimiento, NpgsqlDbType.Text);
            await writer.WriteAsync(cantidad, NpgsqlDbType.Numeric);
            await writer.WriteAsync(stockAnterior, NpgsqlDbType.Numeric);
            await writer.WriteAsync(stockNuevo, NpgsqlDbType.Numeric);
            await writer.WriteAsync("LOADTEST-BULK", NpgsqlDbType.Text);
            await writer.WriteAsync("loadtest@local", NpgsqlDbType.Text);
            await writer.WriteAsync(fecha, NpgsqlDbType.TimestampTz);
        }
        await writer.CompleteAsync();
    }
    sw.Stop();
    Console.WriteLine($"  Movimientos insertados en {sw.Elapsed.TotalSeconds:N2}s ({movimientosCount / Math.Max(1, sw.Elapsed.TotalSeconds):N0} filas/s).");

    // 2) Ventas
    Console.WriteLine($"Insertando {ventasCount:N0} ventas (Observaciones='LOADTEST')...");
    sw.Restart();
    var ventaIds = new int[ventasCount];
    var ventaTotals = new decimal[ventasCount];
    await using (var writer = await conn.BeginBinaryImportAsync(
        "COPY \"Ventas\" (\"Id\",\"SucursalId\",\"ClienteId\",\"NumeroComprobante\",\"FechaUtc\",\"Total\",\"Observaciones\",\"UsuarioEmail\") FROM STDIN (FORMAT BINARY)"))
    {
        for (int i = 0; i < ventasCount; i++)
        {
            var id = ventaIdStart + i;
            ventaIds[i] = id;
            var sucursalId = sucursales[rng.Next(sucursales.Count)];
            var clienteId = clientes[rng.Next(clientes.Count)];
            var fecha = startDate.AddSeconds(rng.Next(0, 365 * 24 * 3600));
            var total = Math.Round((decimal)(rng.NextDouble() * 200 + 1), 2);
            ventaTotals[i] = total;
            var numero = $"LT-{(ventaIdStart + i):D8}";

            await writer.StartRowAsync();
            await writer.WriteAsync(id, NpgsqlDbType.Integer);
            await writer.WriteAsync(sucursalId, NpgsqlDbType.Integer);
            await writer.WriteAsync(clienteId, NpgsqlDbType.Integer);
            await writer.WriteAsync(numero, NpgsqlDbType.Text);
            await writer.WriteAsync(fecha, NpgsqlDbType.TimestampTz);
            await writer.WriteAsync(total, NpgsqlDbType.Numeric);
            await writer.WriteAsync("LOADTEST", NpgsqlDbType.Text);
            await writer.WriteAsync("loadtest@local", NpgsqlDbType.Text);
        }
        await writer.CompleteAsync();
    }
    sw.Stop();
    Console.WriteLine($"  Ventas insertadas en {sw.Elapsed.TotalSeconds:N2}s.");

    // 3) DetallesVenta (2 por venta por defecto)
    Console.WriteLine($"Insertando {detallesCount:N0} detalles de venta...");
    sw.Restart();
    await using (var writer = await conn.BeginBinaryImportAsync(
        "COPY \"DetallesVenta\" (\"Id\",\"VentaId\",\"ProductoId\",\"DescripcionServicio\",\"Cantidad\",\"PrecioUnitario\",\"Subtotal\") FROM STDIN (FORMAT BINARY)"))
    {
        for (int i = 0; i < detallesCount; i++)
        {
            var ventaIndex = i % ventasCount; // reparte 2 por venta cuando detalles=2*ventas
            var ventaId = ventaIds[ventaIndex];
            var productoId = productos[rng.Next(productos.Count)];
            var cantidad = Math.Round((decimal)(rng.NextDouble() * 10 + 0.1), 3);
            // repartir total de la venta entre sus 2 detalles aprox
            var precio = Math.Round(ventaTotals[ventaIndex] / 2 / cantidad, 2);
            if (precio < 0.01m) precio = 0.01m;
            var subtotal = Math.Round(cantidad * precio, 2);

            await writer.StartRowAsync();
            await writer.WriteAsync(detIdStart + i, NpgsqlDbType.Integer);
            await writer.WriteAsync(ventaId, NpgsqlDbType.Integer);
            await writer.WriteAsync(productoId, NpgsqlDbType.Integer);
            await writer.WriteNullAsync(); // DescripcionServicio
            await writer.WriteAsync(cantidad, NpgsqlDbType.Numeric);
            await writer.WriteAsync(precio, NpgsqlDbType.Numeric);
            await writer.WriteAsync(subtotal, NpgsqlDbType.Numeric);
        }
        await writer.CompleteAsync();
    }
    sw.Stop();
    Console.WriteLine($"  Detalles insertados en {sw.Elapsed.TotalSeconds:N2}s.");

    // Fix sequences (because we inserted explicit IDs)
    Console.WriteLine("Actualizando secuencias...");
    await ExecAsync(conn, "SELECT setval(pg_get_serial_sequence('\"MovimientosInventario\"','Id'), GREATEST((SELECT MAX(\"Id\") FROM \"MovimientosInventario\"), 1))");
    await ExecAsync(conn, "SELECT setval(pg_get_serial_sequence('\"Ventas\"','Id'), GREATEST((SELECT MAX(\"Id\") FROM \"Ventas\"), 1))");
    await ExecAsync(conn, "SELECT setval(pg_get_serial_sequence('\"DetallesVenta\"','Id'), GREATEST((SELECT MAX(\"Id\") FROM \"DetallesVenta\"), 1))");

    Console.WriteLine("Ejecutando ANALYZE...");
    await ExecAsync(conn, "ANALYZE \"MovimientosInventario\";");
    await ExecAsync(conn, "ANALYZE \"Ventas\";");
    await ExecAsync(conn, "ANALYZE \"DetallesVenta\";");

    Console.WriteLine("Seed completado.");
    await PrintTableCountsAsync(conn);
}

static async Task RunCleanupAsync(string connectionString)
{
    Console.WriteLine("=== CLEANUP (solo LOADTEST) ===");
    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();

    var sw = Stopwatch.StartNew();
    // Detalles de ventas LOADTEST
    var detDeleted = await ExecCountAsync(conn,
        "DELETE FROM \"DetallesVenta\" WHERE \"VentaId\" IN (SELECT \"Id\" FROM \"Ventas\" WHERE \"Observaciones\" = 'LOADTEST');");
    var ventasDeleted = await ExecCountAsync(conn,
        "DELETE FROM \"Ventas\" WHERE \"Observaciones\" = 'LOADTEST';");
    var movDeleted = await ExecCountAsync(conn,
        "DELETE FROM \"MovimientosInventario\" WHERE \"Referencia\" = 'LOADTEST-BULK';");
    sw.Stop();

    Console.WriteLine($"Eliminados: {detDeleted:N0} DetallesVenta, {ventasDeleted:N0} Ventas, {movDeleted:N0} MovimientosInventario.");
    Console.WriteLine($"Tiempo: {sw.Elapsed.TotalSeconds:N2}s");

    Console.WriteLine("Ejecutando ANALYZE post-cleanup...");
    await ExecAsync(conn, "ANALYZE \"MovimientosInventario\";");
    await ExecAsync(conn, "ANALYZE \"Ventas\";");
    await ExecAsync(conn, "ANALYZE \"DetallesVenta\";");
    await PrintTableCountsAsync(conn);
}

static async Task RunBenchmarkAsync(string connectionString)
{
    Console.WriteLine("=== BENCHMARK LINQ (EF Core, AsNoTracking) ===");

    await using (var connCount = new NpgsqlConnection(connectionString))
    {
        await connCount.OpenAsync();
        await PrintTableCountsAsync(connCount);
    }

    var options = BuildEfOptions(connectionString);
    // pick real ids/dates
    int sucursalId;
    int productoId;
    DateTime minFecha;
    DateTime maxFecha;
    await using (var ctx = new ApplicationDbContext(options))
    {
        sucursalId = await ctx.Sucursales.OrderBy(s => s.Id).Select(s => s.Id).FirstOrDefaultAsync();
        productoId = await ctx.Productos.OrderBy(p => p.Id).Select(p => p.Id).FirstOrDefaultAsync();
        minFecha = await ctx.MovimientosInventario.OrderBy(m => m.FechaUtc).Select(m => m.FechaUtc).FirstOrDefaultAsync();
        maxFecha = await ctx.MovimientosInventario.OrderByDescending(m => m.FechaUtc).Select(m => m.FechaUtc).FirstOrDefaultAsync();
        if (sucursalId == 0 || productoId == 0)
        {
            Console.Error.WriteLine("ERROR: No hay datos base (sucursal/producto) para benchmark.");
            return;
        }
        if (minFecha == default)
        {
            maxFecha = DateTime.UtcNow;
            minFecha = maxFecha.AddDays(-365);
        }
    }

    // Use a 90-day window ending at maxFecha for a realistic filter
    var desde = DateTime.SpecifyKind(maxFecha.AddDays(-90).Date, DateTimeKind.Utc);
    var hasta = DateTime.SpecifyKind(maxFecha.Date.AddDays(1), DateTimeKind.Utc);
    var desde30 = DateTime.SpecifyKind(maxFecha.AddDays(-30).Date, DateTimeKind.Utc);

    Console.WriteLine($"Parámetros: SucursalId={sucursalId}, ProductoId={productoId}, Desde={desde:yyyy-MM-dd}, Hasta={hasta:yyyy-MM-dd}");
    Console.WriteLine();

    var results = new List<BenchResult>();

    results.Add(await BenchAsync("Kardex paginado (pág.1, 25) - sucursal+fechas+join+order", async () =>
    {
        await using var ctx = new ApplicationDbContext(options);
        var q =
            from m in ctx.MovimientosInventario.AsNoTracking()
            join p in ctx.Productos.AsNoTracking() on m.ProductoId equals p.Id
            join s in ctx.Sucursales.AsNoTracking() on m.SucursalId equals s.Id
            where m.SucursalId == sucursalId && m.FechaUtc >= desde && m.FechaUtc < hasta
            orderby m.FechaUtc descending, p.Nombre descending
            select new { m.FechaUtc, Sucursal = s.Nombre, Producto = p.Nombre, p.Codigo, m.TipoBodega, m.TipoMovimiento, m.Cantidad, m.StockAnterior, m.StockNuevo, m.Referencia, m.UsuarioEmail, ProductoId = p.Id };
        var list = await q.Skip(0).Take(25).ToListAsync(); return list.Count;
    }));

    results.Add(await BenchAsync("Kardex paginado profundo (pág.500, 25) - sucursal+fechas", async () =>
    {
        await using var ctx = new ApplicationDbContext(options);
        var q =
            from m in ctx.MovimientosInventario.AsNoTracking()
            join p in ctx.Productos.AsNoTracking() on m.ProductoId equals p.Id
            join s in ctx.Sucursales.AsNoTracking() on m.SucursalId equals s.Id
            where m.SucursalId == sucursalId && m.FechaUtc >= desde && m.FechaUtc < hasta
            orderby m.FechaUtc descending, p.Nombre descending
            select new { m.FechaUtc, Sucursal = s.Nombre, Producto = p.Nombre, p.Codigo, m.TipoBodega, m.TipoMovimiento, m.Cantidad, m.StockAnterior, m.StockNuevo, m.Referencia, m.UsuarioEmail, ProductoId = p.Id };
        var list = await q.Skip(499 * 25).Take(25).ToListAsync(); return list.Count;
    }));

    results.Add(await BenchAsync("Kardex por ProductoId + fechas (pág.1, 25)", async () =>
    {
        await using var ctx = new ApplicationDbContext(options);
        var q =
            from m in ctx.MovimientosInventario.AsNoTracking()
            join p in ctx.Productos.AsNoTracking() on m.ProductoId equals p.Id
            join s in ctx.Sucursales.AsNoTracking() on m.SucursalId equals s.Id
            where m.SucursalId == sucursalId && m.ProductoId == productoId && m.FechaUtc >= desde && m.FechaUtc < hasta
            orderby m.FechaUtc descending
            select new { m.FechaUtc, Sucursal = s.Nombre, Producto = p.Nombre, p.Codigo, m.TipoBodega, m.TipoMovimiento, m.Cantidad, m.StockAnterior, m.StockNuevo, m.Referencia, m.UsuarioEmail, ProductoId = p.Id };
        var list = await q.Skip(0).Take(25).ToListAsync(); return list.Count;
    }));

    results.Add(await BenchAsync("Ventas paginadas (pág.1, 25) Include Cliente + fechas", async () =>
    {
        await using var ctx = new ApplicationDbContext(options);
        var q = ctx.Ventas.AsNoTracking()
            .Include(v => v.Cliente)
            .Include(v => v.Sucursal)
            .Where(v => v.SucursalId == sucursalId && v.FechaUtc >= desde && v.FechaUtc < hasta)
            .OrderByDescending(v => v.FechaUtc).ThenByDescending(v => v.Id);
        var list = await q.Skip(0).Take(25).ToListAsync(); return list.Count;
    }));

    results.Add(await BenchAsync("Agregación ventas por día (últimos 30 días) GroupBy+Sum+Count", async () =>
    {
        await using var ctx = new ApplicationDbContext(options);
        var q = ctx.Ventas.AsNoTracking()
            .Where(v => v.SucursalId == sucursalId && v.FechaUtc >= desde30 && v.FechaUtc < hasta)
            .GroupBy(v => v.FechaUtc.Date)
            .Select(g => new { Dia = g.Key, Total = g.Sum(x => x.Total), Cantidad = g.Count() })
            .OrderBy(x => x.Dia);
        var list = await q.ToListAsync(); return list.Count;
    }));

    Console.WriteLine();
    Console.WriteLine("Resultados (ms):");
    Console.WriteLine(new string('-', 110));
    Console.WriteLine($"{"Consulta",-70} {"Prom(ms)",10} {"Min",10} {"Max",10} {"Filas",8}");
    Console.WriteLine(new string('-', 110));
    foreach (var r in results)
    {
        Console.WriteLine($"{Trunc(r.Name, 70),-70} {r.AvgMs,10:N2} {r.MinMs,10:N2} {r.MaxMs,10:N2} {r.Rows,8}");
    }
    Console.WriteLine(new string('-', 110));

    // EXPLAIN (ANALYZE, BUFFERS)
    Console.WriteLine();
    Console.WriteLine("=== EXPLAIN (ANALYZE, BUFFERS) ===");

    await using (var conn = new NpgsqlConnection(connectionString))
    {
        await conn.OpenAsync();

        var kardexSql = @"
SELECT m.""FechaUtc"", s.""Nombre"" AS ""Sucursal"", p.""Nombre"" AS ""Producto"", p.""Codigo"",
       m.""TipoBodega"", m.""TipoMovimiento"", m.""Cantidad"", m.""StockAnterior"", m.""StockNuevo"",
       m.""Referencia"", m.""UsuarioEmail"", p.""Id"" AS ""ProductoId""
FROM ""MovimientosInventario"" AS m
JOIN ""Productos"" AS p ON m.""ProductoId"" = p.""Id""
JOIN ""Sucursales"" AS s ON m.""SucursalId"" = s.""Id""
WHERE m.""SucursalId"" = @sucursalId AND m.""FechaUtc"" >= @desde AND m.""FechaUtc"" < @hasta
ORDER BY m.""FechaUtc"" DESC, p.""Nombre"" DESC
OFFSET 0 LIMIT 25;";

        Console.WriteLine();
        Console.WriteLine("-- Kardex paginado (pág.1, 25) --");
        await ExplainAsync(conn, kardexSql,
            new NpgsqlParameter("sucursalId", sucursalId),
            new NpgsqlParameter("desde", desde),
            new NpgsqlParameter("hasta", hasta));

        var ventasSql = @"
SELECT v.""Id"", v.""SucursalId"", v.""ClienteId"", v.""NumeroComprobante"", v.""FechaUtc"", v.""Total"", v.""Observaciones"", v.""UsuarioEmail"",
       c.""Id"", c.""Nombre"", c.""Identificacion"", c.""TipoCliente"", c.""EsConsumidorFinal"", c.""Activo""
FROM ""Ventas"" AS v
LEFT JOIN ""Clientes"" AS c ON v.""ClienteId"" = c.""Id""
WHERE v.""SucursalId"" = @sucursalId AND v.""FechaUtc"" >= @desde AND v.""FechaUtc"" < @hasta
ORDER BY v.""FechaUtc"" DESC, v.""Id"" DESC
OFFSET 0 LIMIT 25;";

        Console.WriteLine();
        Console.WriteLine("-- Ventas paginadas (pág.1, 25) --");
        await ExplainAsync(conn, ventasSql,
            new NpgsqlParameter("sucursalId", sucursalId),
            new NpgsqlParameter("desde", desde),
            new NpgsqlParameter("hasta", hasta));

        await PrintTableCountsAsync(conn);
    }
}

static async Task<BenchResult> BenchAsync(string name, Func<Task<int>> action)
{
    // warmup
    await action();
    var times = new List<double>(3);
    int rows = 0;
    for (int i = 0; i < 3; i++)
    {
        var sw = Stopwatch.StartNew();
        rows = await action();
        sw.Stop();
        times.Add(sw.Elapsed.TotalMilliseconds);
    }
    return new BenchResult(name, times.Average(), times.Min(), times.Max(), rows);
}

static async Task ExplainAsync(NpgsqlConnection conn, string sql, params NpgsqlParameter[] parameters)
{
    await using var cmd = conn.CreateCommand();
    cmd.CommandText = "EXPLAIN (ANALYZE, BUFFERS) " + sql;
    foreach (var p in parameters) cmd.Parameters.Add(p);

    var lines = new List<string>();
    await using (var reader = await cmd.ExecuteReaderAsync())
    {
        while (await reader.ReadAsync())
        {
            lines.Add(reader.GetString(0));
        }
    }

    // main plan node: first line
    if (lines.Count > 0)
    {
        Console.WriteLine($"Nodo principal: {lines[0].Trim()}");
    }
    // find index/seq scan mentions summary
    var scanLines = lines.Where(l => l.Contains("Scan", StringComparison.OrdinalIgnoreCase)).Select(l => l.Trim()).Take(6).ToList();
    foreach (var l in scanLines)
    {
        Console.WriteLine($"  Scan: {l}");
    }
    // buffers/execution time
    var tail = lines.Where(l => l.StartsWith("Planning Time", StringComparison.OrdinalIgnoreCase) || l.StartsWith("Execution Time", StringComparison.OrdinalIgnoreCase) || l.StartsWith("Buffers:", StringComparison.OrdinalIgnoreCase)).Take(5);
    foreach (var l in tail) Console.WriteLine($"  {l.Trim()}");

    Console.WriteLine("  (Plan completo):");
    foreach (var l in lines.Take(20)) Console.WriteLine("    " + l);
    if (lines.Count > 20) Console.WriteLine($"    ... ({lines.Count - 20} líneas más)");
}

static async Task<List<int>> LoadIdsAsync(NpgsqlConnection conn, string sql)
{
    var list = new List<int>();
    await using var cmd = conn.CreateCommand();
    cmd.CommandText = sql;
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync()) list.Add(reader.GetInt32(0));
    return list;
}

static async Task<int> NextIdAsync(NpgsqlConnection conn, string tableName)
{
    await using var cmd = conn.CreateCommand();
    cmd.CommandText = $"SELECT COALESCE(MAX(\"Id\"), 0) FROM {tableName};";
    var result = await cmd.ExecuteScalarAsync();
    var max = Convert.ToInt32(result, CultureInfo.InvariantCulture);
    return max + 1;
}

static async Task ExecAsync(NpgsqlConnection conn, string sql)
{
    await using var cmd = conn.CreateCommand();
    cmd.CommandText = sql;
    await cmd.ExecuteNonQueryAsync();
}

static async Task<long> ExecCountAsync(NpgsqlConnection conn, string sql)
{
    await using var cmd = conn.CreateCommand();
    cmd.CommandText = sql;
    var affected = await cmd.ExecuteNonQueryAsync();
    return affected;
}

static async Task PrintTableCountsAsync(NpgsqlConnection conn)
{
    Console.WriteLine("Conteo de filas:");
    foreach (var table in new[] { "MovimientosInventario", "Ventas", "DetallesVenta" })
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT COUNT(*) FROM \"{table}\";";
        var count = Convert.ToInt64(await cmd.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
        Console.WriteLine($"  - {table}: {count:N0}");
    }
}

static string Trunc(string s, int max) => s.Length <= max ? s : s.Substring(0, max - 3) + "...";

internal sealed record BenchResult(string Name, double AvgMs, double MinMs, double MaxMs, int Rows);



