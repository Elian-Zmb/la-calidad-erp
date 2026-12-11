using Npgsql;

namespace LaCalidad.ETL.Pipeline;

public static class PostgresExtractor
{
    public static async Task ExtractAsync(string connectionString, ExtractionResult result, CancellationToken ct = default)
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct);

        // Productos + Categorias
        const string productosSql = @"
SELECT p.""Id"", p.""Codigo"", p.""Nombre"", COALESCE(c.""Nombre"", '') AS ""Categoria"", p.""UnidadMedida"",
       p.""EsDerivado"", p.""PrecioMinorista"", p.""PrecioMayorista""
FROM ""Productos"" p
LEFT JOIN ""Categorias"" c ON c.""Id"" = p.""CategoriaId"";";
        await using (var cmd = new NpgsqlCommand(productosSql, conn))
        await using (var reader = await cmd.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct))
            {
                result.Productos.Add(new ProductoSource(
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetBoolean(5),
                    reader.GetDecimal(6),
                    reader.GetDecimal(7)));
            }
        }

        // Ventas + DetallesVenta
        const string ventasSql = @"
SELECT v.""Id"" AS ""VentaId"", v.""FechaUtc"", v.""SucursalId"", d.""ProductoId"", d.""DescripcionServicio"", d.""Cantidad"", d.""Subtotal""
FROM ""DetallesVenta"" d
INNER JOIN ""Ventas"" v ON v.""Id"" = d.""VentaId"";";
        await using (var cmd = new NpgsqlCommand(ventasSql, conn))
        await using (var reader = await cmd.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct))
            {
                result.VentasDetalles.Add(new VentaDetalleSource(
                    reader.GetInt32(0),
                    reader.GetDateTime(1),
                    reader.GetInt32(2),
                    reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    reader.IsDBNull(4) ? null : reader.GetString(4),
                    reader.GetDecimal(5),
                    reader.GetDecimal(6)));
            }
        }

        // Despostes + agregado de detalles
        const string despostesSql = @"
SELECT d.""Id"", d.""FechaUtc"", d.""SucursalId"", d.""ProductoOrigenId"", d.""PesoOrigen"", d.""PesoMerma"",
       COALESCE(SUM(dd.""PesoObtenido""), 0) AS ""PesoObtenidoTotal""
FROM ""Despostes"" d
LEFT JOIN ""DetallesDesposte"" dd ON dd.""DesposteId"" = d.""Id""
GROUP BY d.""Id"", d.""FechaUtc"", d.""SucursalId"", d.""ProductoOrigenId"", d.""PesoOrigen"", d.""PesoMerma"";";
        await using (var cmd = new NpgsqlCommand(despostesSql, conn))
        await using (var reader = await cmd.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct))
            {
                result.Despostes.Add(new DesposteSource(
                    reader.GetInt32(0),
                    reader.GetDateTime(1),
                    reader.GetInt32(2),
                    reader.GetInt32(3),
                    reader.GetDecimal(4),
                    reader.GetDecimal(5),
                    reader.GetDecimal(6)));
            }
        }
    }
}
