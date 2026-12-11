namespace LaCalidad.ETL.Pipeline;

public static class DataQualityTransformer
{
    public static TransformResult Transform(ExtractionResult source)
    {
        var result = new TransformResult();
        var fechas = new HashSet<DateOnly>();

        // dim_producto
        foreach (var p in source.Productos)
        {
            var codigo = (p.Codigo ?? string.Empty).Trim();
            var nombre = (p.Nombre ?? string.Empty).Trim();
            var categoria = (p.Categoria ?? string.Empty).Trim();
            var unidad = (p.UnidadMedida ?? string.Empty).Trim();

            if (p.ProductoId <= 0 || string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(nombre))
            {
                result.RegistrosDescartadosCalidad++;
                result.Observaciones.Add($"Producto descartado por calidad: Id={p.ProductoId}, Codigo='{p.Codigo}'.");
                continue;
            }

            result.DimProducto.Add(new DimProductoRow(
                p.ProductoId,
                codigo,
                nombre,
                string.IsNullOrWhiteSpace(categoria) ? "Sin categoría" : categoria,
                string.IsNullOrWhiteSpace(unidad) ? "und" : unidad,
                p.EsDerivado,
                p.PrecioMinorista < 0 ? 0 : p.PrecioMinorista,
                p.PrecioMayorista < 0 ? 0 : p.PrecioMayorista,
                DateTime.UtcNow));
        }

        // fact_ventas_diarias (agregado)
        var ventasAgg = new Dictionary<(DateOnly Fecha, int SucursalId, int ProductoId, string Descripcion), (decimal Cantidad, decimal Total, HashSet<int> Tickets)>();
        foreach (var v in source.VentasDetalles)
        {
            if (v.SucursalId <= 0 || v.Cantidad <= 0 || v.Subtotal < 0)
            {
                result.RegistrosDescartadosCalidad++;
                continue;
            }

            var fecha = DateOnly.FromDateTime(v.FechaUtc.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(v.FechaUtc, DateTimeKind.Utc) : v.FechaUtc.ToUniversalTime());
            fechas.Add(fecha);

            var productoId = v.ProductoId ?? 0;
            var descripcion = (v.DescripcionServicio ?? string.Empty).Trim();
            if (productoId == 0 && string.IsNullOrWhiteSpace(descripcion))
                descripcion = "Servicio externo";
            if (productoId != 0 && string.IsNullOrWhiteSpace(descripcion))
            {
                // usar nombre del producto si existe en la dim cargada
                var p = result.DimProducto.FirstOrDefault(x => x.ProductoId == productoId);
                descripcion = p?.Nombre ?? $"Producto {productoId}";
            }
            descripcion = descripcion.Trim();
            if (descripcion.Length > 200) descripcion = descripcion[..200];

            var key = (fecha, v.SucursalId, productoId, descripcion);
            if (!ventasAgg.TryGetValue(key, out var acc))
            {
                acc = (0m, 0m, new HashSet<int>());
                ventasAgg[key] = acc;
            }
            ventasAgg[key] = (acc.Cantidad + v.Cantidad, acc.Total + v.Subtotal, acc.Tickets);
            ventasAgg[key].Tickets.Add(v.VentaId);
        }

        foreach (var kv in ventasAgg)
        {
            result.FactVentasDiarias.Add(new FactVentaDiariaRow(
                kv.Key.Fecha,
                kv.Key.SucursalId,
                kv.Key.ProductoId,
                kv.Key.Descripcion,
                decimal.Round(kv.Value.Cantidad, 3),
                decimal.Round(kv.Value.Total, 2),
                kv.Value.Tickets.Count));
        }

        // fact_desposte_rendimiento
        foreach (var d in source.Despostes)
        {
            if (d.DesposteId <= 0 || d.SucursalId <= 0 || d.ProductoOrigenId <= 0 || d.PesoOrigen <= 0 || d.PesoMerma < 0)
            {
                result.RegistrosDescartadosCalidad++;
                result.Observaciones.Add($"Desposte descartado por calidad: Id={d.DesposteId}.");
                continue;
            }

            var fecha = DateOnly.FromDateTime(d.FechaUtc.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(d.FechaUtc, DateTimeKind.Utc) : d.FechaUtc.ToUniversalTime());
            fechas.Add(fecha);
            var pesoObtenido = d.PesoObtenidoTotal < 0 ? 0 : d.PesoObtenidoTotal;
            var pesoMerma = d.PesoMerma;
            // consistencia: si merma/obtenido no cuadran, no descartar pero normalizar rendimiento con base en origen
            var porcentajeMerma = d.PesoOrigen == 0 ? 0 : decimal.Round((pesoMerma / d.PesoOrigen) * 100m, 2);
            var porcentajeRendimiento = d.PesoOrigen == 0 ? 0 : decimal.Round((pesoObtenido / d.PesoOrigen) * 100m, 2);

            result.FactDesposteRendimiento.Add(new FactDesposteRendimientoRow(
                d.DesposteId,
                fecha,
                d.SucursalId,
                d.ProductoOrigenId,
                decimal.Round(d.PesoOrigen, 3),
                decimal.Round(pesoObtenido, 3),
                decimal.Round(pesoMerma, 3),
                porcentajeMerma,
                porcentajeRendimiento));
        }

        // fact_calidad_operativa_nosql (agregado por fecha/sucursal)
        var calidadAgg = new Dictionary<(DateOnly Fecha, int SucursalId), (int Logs, int Alertas, int Criticas, int Fichas, int Aprobadas)>();

        foreach (var l in source.LogsAuditoria)
        {
            var fecha = DateOnly.FromDateTime(DateTime.SpecifyKind(l.FechaUtc, DateTimeKind.Utc));
            fechas.Add(fecha);
            var key = (fecha, l.SucursalId);
            calidadAgg.TryGetValue(key, out var acc);
            calidadAgg[key] = (acc.Logs + 1, acc.Alertas, acc.Criticas, acc.Fichas, acc.Aprobadas);
        }

        foreach (var a in source.Alertas)
        {
            var fecha = DateOnly.FromDateTime(DateTime.SpecifyKind(a.FechaUtc, DateTimeKind.Utc));
            fechas.Add(fecha);
            var key = (fecha, a.SucursalId);
            calidadAgg.TryGetValue(key, out var acc);
            var critica = string.Equals(a.Severidad?.Trim(), "Critical", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            calidadAgg[key] = (acc.Logs, acc.Alertas + 1, acc.Criticas + critica, acc.Fichas, acc.Aprobadas);
        }

        foreach (var f in source.FichasCalidad)
        {
            var fecha = DateOnly.FromDateTime(DateTime.SpecifyKind(f.FechaUtc, DateTimeKind.Utc));
            fechas.Add(fecha);
            var sucursalId = f.SucursalId ?? 0;
            var key = (fecha, sucursalId);
            calidadAgg.TryGetValue(key, out var acc);
            calidadAgg[key] = (acc.Logs, acc.Alertas, acc.Criticas, acc.Fichas + 1, acc.Aprobadas + (f.Aprobado ? 1 : 0));
        }

        foreach (var kv in calidadAgg)
        {
            var tasa = kv.Value.Fichas == 0 ? 0m : decimal.Round((decimal)kv.Value.Aprobadas * 100m / kv.Value.Fichas, 2);
            result.FactCalidadOperativa.Add(new FactCalidadOperativaRow(
                kv.Key.Fecha, kv.Key.SucursalId,
                kv.Value.Logs, kv.Value.Alertas, kv.Value.Criticas,
                kv.Value.Fichas, kv.Value.Aprobadas, tasa));
        }

        // dim_tiempo
        foreach (var fecha in fechas.OrderBy(x => x))
        {
            var dow = (int)fecha.DayOfWeek; // Sunday=0
            var diaSemanaIso = dow == 0 ? 7 : dow; // 1=Lunes..7=Domingo
            var esFinSemana = diaSemanaIso >= 6;
            result.DimTiempo.Add(new DimTiempoRow(fecha, fecha.Year, fecha.Month, fecha.Day, diaSemanaIso, esFinSemana));
        }

        return result;
    }
}
