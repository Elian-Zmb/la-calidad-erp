using System.Security.Claims;
using LaCalidad.Web.Controllers;
using LaCalidad.Web.Data;
using LaCalidad.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LaCalidad.Web.Tests;

public class VentasYProduccionTests
{
    private static (ApplicationDbContext db, SqliteConnection conn) CreateDb()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(conn)
            .Options;
        var db = new ApplicationDbContext(options);
        db.Database.EnsureCreated();
        return (db, conn);
    }

    private static void AttachController(Controller controller)
    {
        var http = new DefaultHttpContext();
        http.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "tester@local") }, "Test"));
        controller.ControllerContext = new ControllerContext { HttpContext = http };
        controller.TempData = new TempDataDictionary(http, new FakeTempDataProvider());
    }

    private sealed class FakeTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object?> LoadTempData(HttpContext context) => new Dictionary<string, object?>();
        public void SaveTempData(HttpContext context, IDictionary<string, object?> values) { }
    }

    private static Sucursal SeedSucursal(ApplicationDbContext db)
    {
        var s = new Sucursal { Nombre = "Matriz", Activa = true };
        db.Sucursales.Add(s);
        db.SaveChanges();
        return s;
    }

    private static Producto SeedProducto(ApplicationDbContext db, string codigo, string nombre, decimal pMin, decimal pMay = 0)
    {
        var c = db.Categorias.FirstOrDefault();
        if (c == null) { c = new Categoria { Nombre = "Cat", Activa = true }; db.Categorias.Add(c); db.SaveChanges(); }
        var p = new Producto { Codigo = codigo, Nombre = nombre, CategoriaId = c.Id, UnidadMedida = "lb", PrecioMinorista = pMin, PrecioMayorista = pMay, Activo = true };
        db.Productos.Add(p);
        db.SaveChanges();
        return p;
    }

    private static void SeedInventario(ApplicationDbContext db, int sucursalId, int productoId, TipoBodega bodega, decimal cantidad)
    {
        db.Inventarios.Add(new Inventario { SucursalId = sucursalId, ProductoId = productoId, TipoBodega = bodega, CantidadActual = cantidad, UltimaActualizacionUtc = DateTime.UtcNow });
        db.SaveChanges();
    }

    [Fact]
    public async Task CrearLote_Valido_DescuentaInsumos_SumaProductoTerminado_Y_RegistraKardex()
    {
        var (db, conn) = CreateDb();
        await using var _ = conn;
        using var __ = db;

        var sucursal = SeedSucursal(db);
        var insumo = SeedProducto(db, "INS-1", "Insumo A", 1.00m);
        var terminado = SeedProducto(db, "PT-1", "Producto Terminado", 5.00m);
        SeedInventario(db, sucursal.Id, insumo.Id, TipoBodega.Produccion, 20m);
        // inventario destino puede no existir (el controlador lo crea)

        var receta = new Receta
        {
            Nombre = "Receta Test",
            ProductoTerminadoId = terminado.Id,
            RendimientoEsperado = 10m,
            Activa = true,
            Detalles = new List<DetalleReceta> { new() { ProductoInsumoId = insumo.Id, CantidadRequerida = 2m } }
        };
        db.Recetas.Add(receta);
        db.SaveChanges();

        var session = new FakeSessionService { SucursalActivaId = sucursal.Id };
        var mongo = new FakeMongoPersistenciaService();
        var controller = new ProduccionController(db, session, mongo);
        AttachController(controller);

        var lote = new LoteProduccion
        {
            RecetaId = receta.Id,
            FactorEscala = 1.5m,
            CodigoLote = "LOT-TEST-001",
            Observaciones = "prueba"
        };

        var result = await controller.CrearLote(lote);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(ProduccionController.Lotes), redirect.ActionName);
        Assert.True(controller.ModelState.IsValid);

        var loteDb = await db.LotesProduccion.SingleAsync();
        Assert.Equal(15m, loteDb.CantidadProducida); // 10 * 1.5
        Assert.Equal(sucursal.Id, loteDb.SucursalId);

        var invInsumo = await db.Inventarios.SingleAsync(i => i.ProductoId == insumo.Id && i.TipoBodega == TipoBodega.Produccion);
        Assert.Equal(17m, invInsumo.CantidadActual); // 20 - (2*1.5)

        var invTerminado = await db.Inventarios.SingleAsync(i => i.ProductoId == terminado.Id && i.TipoBodega == TipoBodega.Venta);
        Assert.Equal(15m, invTerminado.CantidadActual);

        var movimientos = await db.MovimientosInventario.OrderBy(m => m.Id).ToListAsync();
        Assert.Equal(2, movimientos.Count);
        var salida = Assert.Single(movimientos, m => m.TipoMovimiento == "Salida" && m.ProductoId == insumo.Id);
        Assert.Equal(TipoBodega.Produccion, salida.TipoBodega);
        Assert.Equal(3m, salida.Cantidad);
        Assert.Equal(20m, salida.StockAnterior);
        Assert.Equal(17m, salida.StockNuevo);
        Assert.Contains("LOT-TEST-001", salida.Referencia);

        var entrada = Assert.Single(movimientos, m => m.TipoMovimiento == "Entrada" && m.ProductoId == terminado.Id);
        Assert.Equal(TipoBodega.Venta, entrada.TipoBodega);
        Assert.Equal(15m, entrada.Cantidad);
        Assert.Equal(0m, entrada.StockAnterior);
        Assert.Equal(15m, entrada.StockNuevo);
        Assert.Contains("LOT-TEST-001", entrada.Referencia);
    }

    [Fact]
    public async Task CreateVenta_MayorA50_ConsumidorFinal_EsRechazada()
    {
        var (db, conn) = CreateDb();
        await using var _ = conn;
        using var __ = db;

        var sucursal = SeedSucursal(db);
        var producto = SeedProducto(db, "P-1", "Producto", 30.00m);
        SeedInventario(db, sucursal.Id, producto.Id, TipoBodega.Venta, 100m);
        var consumidorFinal = new Cliente { Identificacion = "9999999999999", Nombre = "Consumidor Final", TipoCliente = TipoCliente.Minorista, EsConsumidorFinal = true, Activo = true };
        db.Clientes.Add(consumidorFinal);
        db.SaveChanges();

        var session = new FakeSessionService { SucursalActivaId = sucursal.Id };
        var mongo = new FakeMongoPersistenciaService();
        var controller = new VentasController(db, session, mongo);
        AttachController(controller);

        var venta = new Venta
        {
            ClienteId = consumidorFinal.Id,
            Detalles = new List<DetalleVenta>
            {
                new() { ProductoId = producto.Id, Cantidad = 2m, PrecioUnitario = 30.00m } // total 60
            }
        };

        var result = await controller.Create(venta);

        var view = Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Contains(controller.ModelState[string.Empty]!.Errors, e => e.ErrorMessage.Contains("no se permite Consumidor Final"));
        Assert.Empty(db.Ventas);
        Assert.Equal(100m, (await db.Inventarios.SingleAsync()).CantidadActual);
        Assert.Null(session.UltimaVentaId);
    }

    [Fact]
    public async Task CreateVenta_Valida_ClienteIdentificado_ConProductoYServicio_DescuentaStock_RegistraKardex_Y_GuardaUltimaVentaId()
    {
        var (db, conn) = CreateDb();
        await using var _ = conn;
        using var __ = db;

        var sucursal = SeedSucursal(db);
        var producto = SeedProducto(db, "P-2", "Producto Venta", 10.00m);
        SeedInventario(db, sucursal.Id, producto.Id, TipoBodega.Venta, 50m);
        var cliente = new Cliente { Identificacion = "1712345678", Nombre = "Cliente Identificado", TipoCliente = TipoCliente.Minorista, EsConsumidorFinal = false, Activo = true };
        db.Clientes.Add(cliente);
        db.SaveChanges();

        var session = new FakeSessionService { SucursalActivaId = sucursal.Id };
        var mongo = new FakeMongoPersistenciaService();
        var controller = new VentasController(db, session, mongo);
        AttachController(controller);

        var venta = new Venta
        {
            ClienteId = cliente.Id,
            Observaciones = "venta prueba",
            Detalles = new List<DetalleVenta>
            {
                new() { ProductoId = producto.Id, Cantidad = 2m, PrecioUnitario = 10.00m }, // producto bodega Venta
                new() { ProductoId = null, DescripcionServicio = "Servicio de corte", Cantidad = 1m, PrecioUnitario = 5.00m } // servicio externo
            }
        };

        var result = await controller.Create(venta);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(VentasController.Details), redirect.ActionName);

        var ventaDb = await db.Ventas.Include(v => v.Detalles).SingleAsync();
        Assert.StartsWith("V-", ventaDb.NumeroComprobante);
        Assert.Equal(25.00m, ventaDb.Total);
        Assert.Equal(cliente.Id, ventaDb.ClienteId);
        Assert.Equal(sucursal.Id, ventaDb.SucursalId);
        Assert.Equal(2, ventaDb.Detalles.Count);
        Assert.Contains(ventaDb.Detalles, d => d.ProductoId == producto.Id && d.Subtotal == 20.00m);
        Assert.Contains(ventaDb.Detalles, d => d.ProductoId == null && d.DescripcionServicio == "Servicio de corte" && d.Subtotal == 5.00m);

        var inv = await db.Inventarios.SingleAsync(i => i.ProductoId == producto.Id && i.TipoBodega == TipoBodega.Venta);
        Assert.Equal(48m, inv.CantidadActual); // 50 - 2

        var movs = await db.MovimientosInventario.ToListAsync();
        var mov = Assert.Single(movs);
        Assert.Equal("Salida", mov.TipoMovimiento);
        Assert.Equal(TipoBodega.Venta, mov.TipoBodega);
        Assert.Equal(producto.Id, mov.ProductoId);
        Assert.Equal(2m, mov.Cantidad);
        Assert.Equal(50m, mov.StockAnterior);
        Assert.Equal(48m, mov.StockNuevo);
        Assert.Equal($"Venta {ventaDb.NumeroComprobante}", mov.Referencia);

        Assert.Equal(ventaDb.Id, session.UltimaVentaId);
    }
}

