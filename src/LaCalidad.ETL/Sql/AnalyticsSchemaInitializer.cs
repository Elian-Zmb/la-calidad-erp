using Npgsql;

namespace LaCalidad.ETL.Sql;

public static class AnalyticsSchemaInitializer
{
    public static async Task EnsureSchemaAsync(string connectionString, CancellationToken ct = default)
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        var sql = @"
CREATE SCHEMA IF NOT EXISTS analytics;

CREATE TABLE IF NOT EXISTS analytics.dim_tiempo (
    fecha date PRIMARY KEY,
    anio int NOT NULL,
    mes int NOT NULL,
    dia int NOT NULL,
    dia_semana int NOT NULL,
    es_fin_semana boolean NOT NULL
);

CREATE TABLE IF NOT EXISTS analytics.dim_producto (
    producto_id int PRIMARY KEY,
    codigo text NOT NULL,
    nombre text NOT NULL,
    categoria text NOT NULL,
    unidad_medida text NOT NULL,
    es_derivado boolean NOT NULL,
    precio_minorista numeric(18,2) NOT NULL,
    precio_mayorista numeric(18,2) NOT NULL,
    actualizado_utc timestamptz NOT NULL
);

CREATE TABLE IF NOT EXISTS analytics.fact_ventas_diarias (
    fecha date NOT NULL,
    sucursal_id int NOT NULL,
    producto_id int NOT NULL,
    descripcion_item text NOT NULL DEFAULT '',
    cantidad_vendida numeric(18,3) NOT NULL,
    total_ingresos numeric(18,2) NOT NULL,
    cantidad_tickets int NOT NULL,
    PRIMARY KEY (fecha, sucursal_id, producto_id, descripcion_item)
);

CREATE TABLE IF NOT EXISTS analytics.fact_desposte_rendimiento (
    desposte_id int PRIMARY KEY,
    fecha date NOT NULL,
    sucursal_id int NOT NULL,
    producto_origen_id int NOT NULL,
    peso_origen numeric(18,3) NOT NULL,
    peso_obtenido_total numeric(18,3) NOT NULL,
    peso_merma numeric(18,3) NOT NULL,
    porcentaje_merma numeric(8,2) NOT NULL,
    porcentaje_rendimiento numeric(8,2) NOT NULL
);

CREATE TABLE IF NOT EXISTS analytics.fact_calidad_operativa_nosql (
    fecha date NOT NULL,
    sucursal_id int NOT NULL,
    total_logs_auditoria int NOT NULL,
    total_alertas int NOT NULL,
    alertas_criticas int NOT NULL,
    fichas_calidad_total int NOT NULL,
    fichas_calidad_aprobadas int NOT NULL,
    tasa_aprobacion numeric(8,2) NOT NULL,
    PRIMARY KEY (fecha, sucursal_id)
);

CREATE TABLE IF NOT EXISTS analytics.etl_ejecuciones_log (
    id serial PRIMARY KEY,
    ejecucion_utc timestamptz NOT NULL,
    estado text NOT NULL,
    registros_extraidos_pg int NOT NULL,
    registros_extraidos_mongo int NOT NULL,
    registros_descartados_calidad int NOT NULL,
    registros_cargados int NOT NULL,
    duracion_ms bigint NOT NULL,
    observaciones text NULL
);
";
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
