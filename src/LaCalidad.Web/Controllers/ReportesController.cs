using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using LaCalidad.Web.Data;
using LaCalidad.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LaCalidad.Web.Controllers;

[Authorize(Roles = "Administrador,CajeroVendedor,BodegueroProduccion")]
public class ReportesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReportesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string reporte = "", DateTime? desde = null, DateTime? hasta = null, int? sucursalId = null, TipoBodega? bodega = null)
    {
        if (string.IsNullOrWhiteSpace(reporte))
        {
            reporte = User.IsInRole("BodegueroProduccion") ? "inventario" : "ventas";
        }
        if (!PuedeVerReporte(reporte)) return Forbid();

        var vm = new ReporteFiltroVm
        {
            Reporte = reporte,
            Desde = desde ?? DateTime.UtcNow.Date.AddDays(-30),
            Hasta = hasta ?? DateTime.UtcNow.Date,
            SucursalId = sucursalId,
            Bodega = bodega,
            Sucursales = new SelectList(await _context.Sucursales.AsNoTracking().OrderBy(s => s.Nombre).ToListAsync(), "Id", "Nombre", sucursalId)
        };

        vm.Resultado = await ObtenerReporteAsync(vm);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Exportar(string reporte, string formato, DateTime? desde, DateTime? hasta, int? sucursalId, TipoBodega? bodega)
    {
        if (!PuedeVerReporte(reporte)) return Forbid();

        var vm = new ReporteFiltroVm
        {
            Reporte = reporte,
            Desde = desde ?? DateTime.UtcNow.Date.AddDays(-30),
            Hasta = hasta ?? DateTime.UtcNow.Date,
            SucursalId = sucursalId,
            Bodega = bodega
        };
        var resultado = await ObtenerReporteAsync(vm);
        var nombre = $"reporte_{reporte}_{DateTime.UtcNow:yyyyMMddHHmmss}";

        return formato.ToLowerInvariant() switch
        {
            "excel" or "xlsx" => ExportarExcel(resultado, nombre),
            "pdf" => ExportarPdf(resultado, nombre),
            "csv" => ExportarCsv(resultado, nombre),
            _ => BadRequest("Formato no soportado.")
        };
    }

    private bool PuedeVerReporte(string reporte)
    {
        if (User.IsInRole("Administrador")) return true;
        if (User.IsInRole("CajeroVendedor")) return reporte == "ventas";
        if (User.IsInRole("BodegueroProduccion"))
            return reporte is "inventario" or "despostes" or "produccion" or "kardex";
        return false;
    }

    private async Task<ReporteResultadoVm> ObtenerReporteAsync(ReporteFiltroVm f)
    {
        var desdeUtc = DateTime.SpecifyKind(f.Desde.Date, DateTimeKind.Utc);
        var hastaUtcExcl = DateTime.SpecifyKind(f.Hasta.Date.AddDays(1), DateTimeKind.Utc);
        var sucursalNombre = f.SucursalId.HasValue
            ? await _context.Sucursales.Where(s => s.Id == f.SucursalId.Value).Select(s => s.Nombre).FirstOrDefaultAsync()
            : "Todas";

        switch (f.Reporte)
        {
            case "ventas":
            {
                var q = _context.Ventas.AsNoTracking()
                    .Include(v => v.Cliente)
                    .Include(v => v.Sucursal)
                    .Where(v => v.FechaUtc >= desdeUtc && v.FechaUtc < hastaUtcExcl);
                if (f.SucursalId.HasValue) q = q.Where(v => v.SucursalId == f.SucursalId.Value);

                var datos = await q.OrderByDescending(v => v.FechaUtc)
                    .Select(v => new
                    {
                        Fecha = v.FechaUtc,
                        Comprobante = v.NumeroComprobante,
                        Cliente = v.Cliente != null ? v.Cliente.Nombre : "",
                        Identificacion = v.Cliente != null ? v.Cliente.Identificacion : "",
                        Sucursal = v.Sucursal != null ? v.Sucursal.Nombre : "",
                        v.Total
                    }).ToListAsync();

                var porCliente = datos.GroupBy(x => new { x.Cliente, x.Identificacion })
                    .Select(g => new { g.Key.Cliente, g.Key.Identificacion, Tickets = g.Count(), Total = g.Sum(x => x.Total) })
                    .OrderByDescending(x => x.Total).ToList();
                var porFecha = datos.GroupBy(x => x.Fecha.Date)
                    .Select(g => new { Fecha = g.Key, Tickets = g.Count(), Total = g.Sum(x => x.Total) })
                    .OrderBy(x => x.Fecha).ToList();

                return new ReporteResultadoVm
                {
                    Titulo = "Ventas por período",
                    Subtitulo = $"Período: {f.Desde:yyyy-MM-dd} a {f.Hasta:yyyy-MM-dd} | Sucursal: {sucursalNombre}",
                    Resumen = new() {
                        ["Total ventas"] = datos.Sum(x => x.Total).ToString("N2"),
                        ["Cantidad tickets"] = datos.Count.ToString(),
                        ["Ticket promedio"] = (datos.Count == 0 ? 0 : datos.Sum(x => x.Total) / datos.Count).ToString("N2")
                    },
                    Tablas = new()
                    {
                        Tabla("Desglose por cliente", new[]{"Cliente","Identificación","Tickets","Total"},
                            porCliente.Select(x => new[]{x.Cliente,x.Identificacion,x.Tickets.ToString(),"$"+x.Total.ToString("N2")}).ToList()),
                        Tabla("Desglose por fecha", new[]{"Fecha","Tickets","Total"},
                            porFecha.Select(x => new[]{x.Fecha.ToString("yyyy-MM-dd"),x.Tickets.ToString(),"$"+x.Total.ToString("N2")}).ToList()),
                        Tabla("Detalle de ventas", new[]{"Fecha (UTC)","Comprobante","Cliente","Sucursal","Total"},
                            datos.Select(x => new[]{x.Fecha.ToString("yyyy-MM-dd HH:mm"),x.Comprobante,x.Cliente,x.Sucursal,"$"+x.Total.ToString("N2")}).ToList())
                    }
                };
            }
            case "inventario":
            {
                var q = _context.Inventarios.AsNoTracking()
                    .Include(i => i.Producto).ThenInclude(p => p!.Categoria)
                    .Include(i => i.Sucursal)
                    .AsQueryable();
                if (f.SucursalId.HasValue) q = q.Where(i => i.SucursalId == f.SucursalId.Value);
                if (f.Bodega.HasValue) q = q.Where(i => i.TipoBodega == f.Bodega.Value);

                var datos = await q.OrderBy(i => i.Sucursal!.Nombre).ThenBy(i => i.TipoBodega).ThenBy(i => i.Producto!.Nombre)
                    .Select(i => new {
                        Sucursal = i.Sucursal!.Nombre,
                        Producto = i.Producto!.Nombre,
                        Codigo = i.Producto.Codigo,
                        Categoria = i.Producto.Categoria != null ? i.Producto.Categoria.Nombre : "",
                        Bodega = i.TipoBodega.ToString(),
                        Cantidad = i.CantidadActual,
                        StockMinimo = i.Producto.StockMinimo,
                        Unidad = i.Producto.UnidadMedida
                    }).ToListAsync();

                var alertas = datos.Where(x => x.Cantidad <= x.StockMinimo).ToList();
                return new ReporteResultadoVm
                {
                    Titulo = "Inventario actual por bodega",
                    Subtitulo = $"Sucursal: {sucursalNombre} | Bodega: {(f.Bodega?.ToString() ?? "Todas")}",
                    Resumen = new() {
                        ["Registros"] = datos.Count.ToString(),
                        ["Total unidades"] = datos.Sum(x => x.Cantidad).ToString("N3"),
                        ["Alertas stock bajo"] = alertas.Count.ToString()
                    },
                    Tablas = new()
                    {
                        Tabla("Alertas de stock bajo (Cantidad <= Stock mínimo)", new[]{"Sucursal","Producto","Código","Bodega","Cantidad","Stock mín.","Unidad"},
                            alertas.Select(x => new[]{x.Sucursal,x.Producto,x.Codigo,x.Bodega,x.Cantidad.ToString("N3"),x.StockMinimo.ToString("N3"),x.Unidad}).ToList()),
                        Tabla("Inventario actual", new[]{"Sucursal","Producto","Código","Categoría","Bodega","Cantidad","Stock mín.","Unidad"},
                            datos.Select(x => new[]{x.Sucursal,x.Producto,x.Codigo,x.Categoria,x.Bodega,x.Cantidad.ToString("N3"),x.StockMinimo.ToString("N3"),x.Unidad}).ToList())
                    }
                };
            }
            case "despostes":
            {
                var q = _context.Despostes.AsNoTracking()
                    .Include(d => d.ProductoOrigen)
                    .Include(d => d.Sucursal)
                    .Where(d => d.FechaUtc >= desdeUtc && d.FechaUtc < hastaUtcExcl);
                if (f.SucursalId.HasValue) q = q.Where(d => d.SucursalId == f.SucursalId.Value);

                var datos = await q.OrderByDescending(d => d.FechaUtc)
                    .Select(d => new {
                        Fecha = d.FechaUtc,
                        Sucursal = d.Sucursal != null ? d.Sucursal.Nombre : "",
                        Origen = d.ProductoOrigen != null ? d.ProductoOrigen.Nombre : "",
                        d.PesoOrigen,
                        d.PesoMerma,
                        PorcentajeMerma = d.PesoOrigen > 0 ? (d.PesoMerma / d.PesoOrigen) * 100m : 0m
                    }).ToListAsync();

                return new ReporteResultadoVm
                {
                    Titulo = "Despostes y porcentaje de merma",
                    Subtitulo = $"Período: {f.Desde:yyyy-MM-dd} a {f.Hasta:yyyy-MM-dd} | Sucursal: {sucursalNombre}",
                    Resumen = new() {
                        ["Despostes"] = datos.Count.ToString(),
                        ["Peso origen total"] = datos.Sum(x => x.PesoOrigen).ToString("N3"),
                        ["Merma total"] = datos.Sum(x => x.PesoMerma).ToString("N3"),
                        ["% merma promedio"] = (datos.Count == 0 ? 0 : datos.Average(x => x.PorcentajeMerma)).ToString("N2") + "%"
                    },
                    Tablas = new()
                    {
                        Tabla("Detalle de despostes", new[]{"Fecha (UTC)","Sucursal","Producto origen","Peso origen","Peso merma","% merma"},
                            datos.Select(x => new[]{x.Fecha.ToString("yyyy-MM-dd HH:mm"),x.Sucursal,x.Origen,x.PesoOrigen.ToString("N3"),x.PesoMerma.ToString("N3"),x.PorcentajeMerma.ToString("N2")+"%"}).ToList())
                    }
                };
            }
            case "produccion":
            {
                var q = _context.LotesProduccion.AsNoTracking()
                    .Include(l => l.Sucursal)
                    .Include(l => l.Receta).ThenInclude(r => r!.ProductoTerminado)
                    .Where(l => l.FechaUtc >= desdeUtc && l.FechaUtc < hastaUtcExcl);
                if (f.SucursalId.HasValue) q = q.Where(l => l.SucursalId == f.SucursalId.Value);

                var datos = await q.OrderByDescending(l => l.FechaUtc)
                    .Select(l => new {
                        Fecha = l.FechaUtc,
                        l.CodigoLote,
                        Sucursal = l.Sucursal != null ? l.Sucursal.Nombre : "",
                        Receta = l.Receta != null ? l.Receta.Nombre : "",
                        Producto = l.Receta != null && l.Receta.ProductoTerminado != null ? l.Receta.ProductoTerminado.Nombre : "",
                        l.CantidadProducida,
                        l.CostoTotalEstimado,
                        l.CostoUnitario
                    }).ToListAsync();

                return new ReporteResultadoVm
                {
                    Titulo = "Producción y costos unitarios por lote",
                    Subtitulo = $"Período: {f.Desde:yyyy-MM-dd} a {f.Hasta:yyyy-MM-dd} | Sucursal: {sucursalNombre}",
                    Resumen = new() {
                        ["Lotes"] = datos.Count.ToString(),
                        ["Cantidad producida"] = datos.Sum(x => x.CantidadProducida).ToString("N3"),
                        ["Costo total estimado"] = datos.Sum(x => x.CostoTotalEstimado).ToString("N2"),
                        ["Costo unitario promedio"] = (datos.Count == 0 ? 0 : datos.Average(x => x.CostoUnitario)).ToString("N2")
                    },
                    Tablas = new()
                    {
                        Tabla("Lotes de producción", new[]{"Fecha (UTC)","Lote","Sucursal","Receta","Producto","Cantidad","Costo total","Costo unit."},
                            datos.Select(x => new[]{x.Fecha.ToString("yyyy-MM-dd HH:mm"),x.CodigoLote,x.Sucursal,x.Receta,x.Producto,x.CantidadProducida.ToString("N3"),"$"+x.CostoTotalEstimado.ToString("N2"),"$"+x.CostoUnitario.ToString("N2")}).ToList())
                    }
                };
            }
            case "kardex":
            default:
            {
                var q = from m in _context.MovimientosInventario.AsNoTracking()
                        join p in _context.Productos.AsNoTracking() on m.ProductoId equals p.Id
                        join s in _context.Sucursales.AsNoTracking() on m.SucursalId equals s.Id
                        where m.FechaUtc >= desdeUtc && m.FechaUtc < hastaUtcExcl
                        select new { m.FechaUtc, Sucursal = s.Nombre, SucursalId = s.Id, Producto = p.Nombre, Codigo = p.Codigo, Bodega = m.TipoBodega, m.TipoMovimiento, m.Cantidad, m.StockAnterior, m.StockNuevo, m.Referencia, m.UsuarioEmail };

                if (f.SucursalId.HasValue) q = q.Where(x => x.SucursalId == f.SucursalId.Value);
                if (f.Bodega.HasValue) q = q.Where(x => x.Bodega == f.Bodega.Value);

                var datos = await q.OrderByDescending(x => x.FechaUtc).Take(5000)
                    .Select(x => new { x.FechaUtc, x.Sucursal, x.Producto, x.Codigo, Bodega = x.Bodega.ToString(), x.TipoMovimiento, x.Cantidad, x.StockAnterior, x.StockNuevo, x.Referencia, x.UsuarioEmail })
                    .ToListAsync();

                return new ReporteResultadoVm
                {
                    Titulo = "Movimientos de Kardex por período",
                    Subtitulo = $"Período: {f.Desde:yyyy-MM-dd} a {f.Hasta:yyyy-MM-dd} | Sucursal: {sucursalNombre} | Bodega: {(f.Bodega?.ToString() ?? "Todas")} (máx. 5000 filas)",
                    Resumen = new() {
                        ["Movimientos"] = datos.Count.ToString(),
                        ["Entradas"] = datos.Where(x => x.TipoMovimiento == "Entrada").Sum(x => x.Cantidad).ToString("N3"),
                        ["Salidas"] = datos.Where(x => x.TipoMovimiento == "Salida").Sum(x => x.Cantidad).ToString("N3")
                    },
                    Tablas = new()
                    {
                        Tabla("Kardex", new[]{"Fecha (UTC)","Sucursal","Producto","Código","Bodega","Tipo","Cantidad","Stock ant.","Stock nuevo","Referencia","Usuario"},
                            datos.Select(x => new[]{x.FechaUtc.ToString("yyyy-MM-dd HH:mm"),x.Sucursal,x.Producto,x.Codigo,x.Bodega,x.TipoMovimiento,x.Cantidad.ToString("N3"),x.StockAnterior.ToString("N3"),x.StockNuevo.ToString("N3"),x.Referencia ?? "",x.UsuarioEmail ?? ""}).ToList())
                    }
                };
            }
        }
    }

    private static ReporteTablaVm Tabla(string titulo, string[] columnas, List<string[]> filas)
        => new() { Titulo = titulo, Columnas = columnas, Filas = filas };

    private FileContentResult ExportarCsv(ReporteResultadoVm r, string nombre)
    {
        var sb = new StringBuilder();
        sb.AppendLine(EscapeCsv(r.Titulo));
        sb.AppendLine(EscapeCsv(r.Subtitulo));
        sb.AppendLine();
        foreach (var kv in r.Resumen)
            sb.AppendLine($"{EscapeCsv(kv.Key)},{EscapeCsv(kv.Value)}");
        foreach (var t in r.Tablas)
        {
            sb.AppendLine();
            sb.AppendLine(EscapeCsv(t.Titulo));
            sb.AppendLine(string.Join(",", t.Columnas.Select(EscapeCsv)));
            foreach (var fila in t.Filas)
                sb.AppendLine(string.Join(",", fila.Select(EscapeCsv)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", nombre + ".csv");
    }

    private static string EscapeCsv(string? value)
    {
        value ??= string.Empty;
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n') || value.Contains('\r'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }

    private FileContentResult ExportarExcel(ReporteResultadoVm r, string nombre)
    {
        using var wb = new XLWorkbook();
        foreach (var t in r.Tablas)
        {
            var sheetName = SanitizeSheetName(t.Titulo);
            var ws = wb.Worksheets.Add(sheetName);
            int row = 1;
            ws.Cell(row, 1).Value = r.Titulo;
            ws.Cell(row, 1).Style.Font.Bold = true;
            row++;
            ws.Cell(row, 1).Value = r.Subtitulo;
            row += 2;
            foreach (var kv in r.Resumen)
            {
                ws.Cell(row, 1).Value = kv.Key;
                ws.Cell(row, 2).Value = kv.Value;
                ws.Cell(row, 1).Style.Font.Bold = true;
                row++;
            }
            row++;
            for (int c = 0; c < t.Columnas.Length; c++)
            {
                ws.Cell(row, c + 1).Value = t.Columnas[c];
                ws.Cell(row, c + 1).Style.Font.Bold = true;
                ws.Cell(row, c + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#F4EBDD");
            }
            row++;
            foreach (var fila in t.Filas)
            {
                for (int c = 0; c < fila.Length && c < t.Columnas.Length; c++)
                    ws.Cell(row, c + 1).Value = fila[c];
                row++;
            }
            ws.Columns().AdjustToContents();
        }
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombre + ".xlsx");
    }

    private static string SanitizeSheetName(string name)
    {
        var invalid = new[] { '\\', '/', '*', '?', ':', '[', ']' };
        var cleaned = new string(name.Select(ch => invalid.Contains(ch) ? ' ' : ch).ToArray()).Trim();
        if (cleaned.Length > 31) cleaned = cleaned.Substring(0, 31);
        return string.IsNullOrWhiteSpace(cleaned) ? "Reporte" : cleaned;
    }

    private FileContentResult ExportarPdf(ReporteResultadoVm r, string nombre)
    {
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(20);
                page.Size(PageSizes.A4.Landscape());
                page.DefaultTextStyle(x => x.FontSize(9));
                page.Header().Column(col =>
                {
                    col.Item().Text(r.Titulo).FontSize(16).SemiBold().FontColor("#6B1D2A");
                    col.Item().Text(r.Subtitulo).FontSize(9).FontColor("#555555");
                    col.Item().Text($"Generado (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm}").FontSize(8).FontColor("#777777");
                });
                page.Content().Column(col =>
                {
                    col.Spacing(5);
                    col.Item().Row(row =>
                    {
                        foreach (var kv in r.Resumen)
                        {
                            row.RelativeItem().Border(1).BorderColor("#E5DCC8").Padding(4).Column(c =>
                            {
                                c.Item().Text(kv.Key).FontSize(8).FontColor("#666666");
                                c.Item().Text(kv.Value).FontSize(11).SemiBold();
                            });
                        }
                    });

                    foreach (var t in r.Tablas)
                    {
                        col.Item().PaddingTop(8).Text(t.Titulo).SemiBold().FontSize(10);
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                foreach (var _ in t.Columnas) cols.RelativeColumn();
                            });
                            table.Header(header =>
                            {
                                foreach (var c in t.Columnas)
                                    header.Cell().Background("#F4EBDD").Padding(3).Text(c).SemiBold().FontSize(8);
                            });
                            foreach (var fila in t.Filas.Take(500))
                            {
                                foreach (var cell in fila)
                                    table.Cell().BorderBottom(0.5f).BorderColor("#EEEEEE").Padding(2).Text(cell ?? string.Empty).FontSize(7);
                            }
                        });
                        if (t.Filas.Count > 500)
                            col.Item().Text($"(Mostrando 500 de {t.Filas.Count} filas en PDF; use Excel/CSV para el detalle completo.)").FontSize(8).FontColor("#A04040");
                    }
                });
                page.Footer().AlignRight().Text(x => { x.Span("La Calidad ERP - "); x.CurrentPageNumber(); x.Span(" / "); x.TotalPages(); });
            });
        });

        var bytes = doc.GeneratePdf();
        return File(bytes, "application/pdf", nombre + ".pdf");
    }
}

public class ReporteFiltroVm
{
    public string Reporte { get; set; } = "ventas";
    public DateTime Desde { get; set; }
    public DateTime Hasta { get; set; }
    public int? SucursalId { get; set; }
    public TipoBodega? Bodega { get; set; }
    public SelectList? Sucursales { get; set; }
    public ReporteResultadoVm? Resultado { get; set; }
}

public class ReporteResultadoVm
{
    public string Titulo { get; set; } = string.Empty;
    public string Subtitulo { get; set; } = string.Empty;
    public Dictionary<string, string> Resumen { get; set; } = new();
    public List<ReporteTablaVm> Tablas { get; set; } = new();
}

public class ReporteTablaVm
{
    public string Titulo { get; set; } = string.Empty;
    public string[] Columnas { get; set; } = Array.Empty<string>();
    public List<string[]> Filas { get; set; } = new();
}
