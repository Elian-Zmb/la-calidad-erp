using Npgsql;
using NpgsqlTypes;

namespace LaCalidad.ETL.Pipeline;

public static class AnalyticsLoader
{
    public static async Task<int> LoadAsync(string connectionString, TransformResult data, CancellationToken ct = default)
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        var loaded = 0;
        loaded += await UpsertDimTiempoAsync(conn, tx, data.DimTiempo, ct);
        loaded += await UpsertDimProductoAsync(conn, tx, data.DimProducto, ct);
        loaded += await UpsertFactVentasAsync(conn, tx, data.FactVentasDiarias, ct);
        loaded += await UpsertFactDesposteAsync(conn, tx, data.FactDesposteRendimiento, ct);
        loaded += await UpsertFactCalidadAsync(conn, tx, data.FactCalidadOperativa, ct);

        await tx.CommitAsync(ct);
        return loaded;
    }

    public static async Task RegistrarEjecucionAsync(string connectionString, EtlExecutionLog log, CancellationToken ct = default)
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);
        const string sql = @"
INSERT INTO analytics.etl_ejecuciones_log
(ejecucion_utc, estado, registros_extraidos_pg, registros_extraidos_mongo, registros_descartados_calidad, registros_cargados, duracion_ms, observaciones)
VALUES (@ejecucion_utc, @estado, @pg, @mongo, @descartados, @cargados, @duracion_ms, @obs);";
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("ejecucion_utc", log.EjecucionUtc);
        cmd.Parameters.AddWithValue("estado", log.Estado);
        cmd.Parameters.AddWithValue("pg", log.RegistrosExtraidosPg);
        cmd.Parameters.AddWithValue("mongo", log.RegistrosExtraidosMongo);
        cmd.Parameters.AddWithValue("descartados", log.RegistrosDescartadosCalidad);
        cmd.Parameters.AddWithValue("cargados", log.RegistrosCargados);
        cmd.Parameters.AddWithValue("duracion_ms", log.DuracionMs);
        cmd.Parameters.AddWithValue("obs", (object?)log.Observaciones ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public static void ImprimirResumen(EtlExecutionLog log)
    {
        Console.WriteLine();
        Console.WriteLine("========== RESUMEN EJECUCIÓN ETL ==========");
        Console.WriteLine($"Estado:                      {log.Estado}");
        Console.WriteLine($"Ejecución UTC:               {log.EjecucionUtc:yyyy-MM-dd HH:mm:ss}Z");
        Console.WriteLine($"Registros extraídos PG:      {log.RegistrosExtraidosPg}");
        Console.WriteLine($"Registros extraídos Mongo:   {log.RegistrosExtraidosMongo}");
        Console.WriteLine($"Registros descartados (DQ):  {log.RegistrosDescartadosCalidad}");
        Console.WriteLine($"Registros cargados (UPSERT): {log.RegistrosCargados}");
        Console.WriteLine($"Duración (ms):               {log.DuracionMs}");
        if (!string.IsNullOrWhiteSpace(log.Observaciones))
            Console.WriteLine($"Observaciones:               {log.Observaciones}");
        Console.WriteLine("===========================================");
    }

    private static async Task<int> UpsertDimTiempoAsync(NpgsqlConnection conn, NpgsqlTransaction tx, List<DimTiempoRow> rows, CancellationToken ct)
    {
        const string sql = @"
INSERT INTO analytics.dim_tiempo (fecha, anio, mes, dia, dia_semana, es_fin_semana)
VALUES (@fecha, @anio, @mes, @dia, @dia_semana, @es_fin_semana)
ON CONFLICT (fecha) DO UPDATE SET
    anio = EXCLUDED.anio,
    mes = EXCLUDED.mes,
    dia = EXCLUDED.dia,
    dia_semana = EXCLUDED.dia_semana,
    es_fin_semana = EXCLUDED.es_fin_semana;";
        var count = 0;
        foreach (var r in rows)
        {
            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("fecha", r.Fecha);
            cmd.Parameters.AddWithValue("anio", r.Anio);
            cmd.Parameters.AddWithValue("mes", r.Mes);
            cmd.Parameters.AddWithValue("dia", r.Dia);
            cmd.Parameters.AddWithValue("dia_semana", r.DiaSemana);
            cmd.Parameters.AddWithValue("es_fin_semana", r.EsFinSemana);
            count += await cmd.ExecuteNonQueryAsync(ct);
        }
        return count;
    }

    private static async Task<int> UpsertDimProductoAsync(NpgsqlConnection conn, NpgsqlTransaction tx, List<DimProductoRow> rows, CancellationToken ct)
    {
        const string sql = @"
INSERT INTO analytics.dim_producto (producto_id, codigo, nombre, categoria, unidad_medida, es_derivado, precio_minorista, precio_mayorista, actualizado_utc)
VALUES (@id, @codigo, @nombre, @categoria, @unidad, @es_derivado, @pmin, @pmay, @actualizado_utc)
ON CONFLICT (producto_id) DO UPDATE SET
    codigo = EXCLUDED.codigo,
    nombre = EXCLUDED.nombre,
    categoria = EXCLUDED.categoria,
    unidad_medida = EXCLUDED.unidad_medida,
    es_derivado = EXCLUDED.es_derivado,
    precio_minorista = EXCLUDED.precio_minorista,
    precio_mayorista = EXCLUDED.precio_mayorista,
    actualizado_utc = EXCLUDED.actualizado_utc;";
        var count = 0;
        foreach (var r in rows)
        {
            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("id", r.ProductoId);
            cmd.Parameters.AddWithValue("codigo", r.Codigo);
            cmd.Parameters.AddWithValue("nombre", r.Nombre);
            cmd.Parameters.AddWithValue("categoria", r.Categoria);
            cmd.Parameters.AddWithValue("unidad", r.UnidadMedida);
            cmd.Parameters.AddWithValue("es_derivado", r.EsDerivado);
            cmd.Parameters.AddWithValue("pmin", r.PrecioMinorista);
            cmd.Parameters.AddWithValue("pmay", r.PrecioMayorista);
            cmd.Parameters.AddWithValue("actualizado_utc", r.ActualizadoUtc);
            count += await cmd.ExecuteNonQueryAsync(ct);
        }
        return count;
    }

    private static async Task<int> UpsertFactVentasAsync(NpgsqlConnection conn, NpgsqlTransaction tx, List<FactVentaDiariaRow> rows, CancellationToken ct)
    {
        const string sql = @"
INSERT INTO analytics.fact_ventas_diarias (fecha, sucursal_id, producto_id, descripcion_item, cantidad_vendida, total_ingresos, cantidad_tickets)
VALUES (@fecha, @sucursal_id, @producto_id, @descripcion, @cantidad, @total, @tickets)
ON CONFLICT (fecha, sucursal_id, producto_id, descripcion_item) DO UPDATE SET
    cantidad_vendida = EXCLUDED.cantidad_vendida,
    total_ingresos = EXCLUDED.total_ingresos,
    cantidad_tickets = EXCLUDED.cantidad_tickets;";
        var count = 0;
        foreach (var r in rows)
        {
            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("fecha", r.Fecha);
            cmd.Parameters.AddWithValue("sucursal_id", r.SucursalId);
            cmd.Parameters.AddWithValue("producto_id", r.ProductoId);
            cmd.Parameters.AddWithValue("descripcion", r.DescripcionItem);
            cmd.Parameters.AddWithValue("cantidad", r.CantidadVendida);
            cmd.Parameters.AddWithValue("total", r.TotalIngresos);
            cmd.Parameters.AddWithValue("tickets", r.CantidadTickets);
            count += await cmd.ExecuteNonQueryAsync(ct);
        }
        return count;
    }

    private static async Task<int> UpsertFactDesposteAsync(NpgsqlConnection conn, NpgsqlTransaction tx, List<FactDesposteRendimientoRow> rows, CancellationToken ct)
    {
        const string sql = @"
INSERT INTO analytics.fact_desposte_rendimiento
(desposte_id, fecha, sucursal_id, producto_origen_id, peso_origen, peso_obtenido_total, peso_merma, porcentaje_merma, porcentaje_rendimiento)
VALUES (@id, @fecha, @sucursal_id, @producto_origen_id, @peso_origen, @peso_obtenido, @peso_merma, @porc_merma, @porc_rend)
ON CONFLICT (desposte_id) DO UPDATE SET
    fecha = EXCLUDED.fecha,
    sucursal_id = EXCLUDED.sucursal_id,
    producto_origen_id = EXCLUDED.producto_origen_id,
    peso_origen = EXCLUDED.peso_origen,
    peso_obtenido_total = EXCLUDED.peso_obtenido_total,
    peso_merma = EXCLUDED.peso_merma,
    porcentaje_merma = EXCLUDED.porcentaje_merma,
    porcentaje_rendimiento = EXCLUDED.porcentaje_rendimiento;";
        var count = 0;
        foreach (var r in rows)
        {
            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("id", r.DesposteId);
            cmd.Parameters.AddWithValue("fecha", r.Fecha);
            cmd.Parameters.AddWithValue("sucursal_id", r.SucursalId);
            cmd.Parameters.AddWithValue("producto_origen_id", r.ProductoOrigenId);
            cmd.Parameters.AddWithValue("peso_origen", r.PesoOrigen);
            cmd.Parameters.AddWithValue("peso_obtenido", r.PesoObtenidoTotal);
            cmd.Parameters.AddWithValue("peso_merma", r.PesoMerma);
            cmd.Parameters.AddWithValue("porc_merma", r.PorcentajeMerma);
            cmd.Parameters.AddWithValue("porc_rend", r.PorcentajeRendimiento);
            count += await cmd.ExecuteNonQueryAsync(ct);
        }
        return count;
    }

    private static async Task<int> UpsertFactCalidadAsync(NpgsqlConnection conn, NpgsqlTransaction tx, List<FactCalidadOperativaRow> rows, CancellationToken ct)
    {
        const string sql = @"
INSERT INTO analytics.fact_calidad_operativa_nosql
(fecha, sucursal_id, total_logs_auditoria, total_alertas, alertas_criticas, fichas_calidad_total, fichas_calidad_aprobadas, tasa_aprobacion)
VALUES (@fecha, @sucursal_id, @logs, @alertas, @criticas, @fichas, @aprobadas, @tasa)
ON CONFLICT (fecha, sucursal_id) DO UPDATE SET
    total_logs_auditoria = EXCLUDED.total_logs_auditoria,
    total_alertas = EXCLUDED.total_alertas,
    alertas_criticas = EXCLUDED.alertas_criticas,
    fichas_calidad_total = EXCLUDED.fichas_calidad_total,
    fichas_calidad_aprobadas = EXCLUDED.fichas_calidad_aprobadas,
    tasa_aprobacion = EXCLUDED.tasa_aprobacion;";
        var count = 0;
        foreach (var r in rows)
        {
            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("fecha", r.Fecha);
            cmd.Parameters.AddWithValue("sucursal_id", r.SucursalId);
            cmd.Parameters.AddWithValue("logs", r.TotalLogsAuditoria);
            cmd.Parameters.AddWithValue("alertas", r.TotalAlertas);
            cmd.Parameters.AddWithValue("criticas", r.AlertasCriticas);
            cmd.Parameters.AddWithValue("fichas", r.FichasCalidadTotal);
            cmd.Parameters.AddWithValue("aprobadas", r.FichasCalidadAprobadas);
            cmd.Parameters.AddWithValue("tasa", r.TasaAprobacion);
            count += await cmd.ExecuteNonQueryAsync(ct);
        }
        return count;
    }
}

public sealed record EtlExecutionLog(
    DateTime EjecucionUtc,
    string Estado,
    int RegistrosExtraidosPg,
    int RegistrosExtraidosMongo,
    int RegistrosDescartadosCalidad,
    int RegistrosCargados,
    long DuracionMs,
    string? Observaciones);
