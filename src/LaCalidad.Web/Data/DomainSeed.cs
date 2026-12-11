using LaCalidad.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace LaCalidad.Web.Data;

public static class DomainSeed
{
    public static async Task RunAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Sucursal
        var sucursal = await context.Sucursales.FirstOrDefaultAsync(s => s.Nombre == "Matriz Santo Domingo");
        if (sucursal is null)
        {
            sucursal = new Sucursal
            {
                Nombre = "Matriz Santo Domingo",
                Direccion = "Santo Domingo, Ecuador",
                Telefono = "000-000-0000",
                Activa = true
            };
            context.Sucursales.Add(sucursal);
            await context.SaveChangesAsync();
        }

        // Categorías
        var categoriasNombres = new[] { "Res", "Cerdo", "Pollo", "Derivados / Embutidos" };
        foreach (var nombre in categoriasNombres)
        {
            if (!await context.Categorias.AnyAsync(c => c.Nombre == nombre))
            {
                context.Categorias.Add(new Categoria { Nombre = nombre, Activa = true });
            }
        }
        await context.SaveChangesAsync();

        var catRes = await context.Categorias.FirstAsync(c => c.Nombre == "Res");
        var catCerdo = await context.Categorias.FirstAsync(c => c.Nombre == "Cerdo");
        var catPollo = await context.Categorias.FirstAsync(c => c.Nombre == "Pollo");
        var catDerivados = await context.Categorias.FirstAsync(c => c.Nombre == "Derivados / Embutidos");

        // Proveedores
        if (!await context.Proveedores.AnyAsync(p => p.Identificacion == "1790012345001"))
        {
            context.Proveedores.Add(new Proveedor
            {
                Identificacion = "1790012345001",
                Nombre = "Ganadería San Pedro",
                Telefono = "0990001111",
                Direccion = "Santo Domingo",
                Activo = true
            });
        }
        if (!await context.Proveedores.AnyAsync(p => p.Identificacion == "1790098765001"))
        {
            context.Proveedores.Add(new Proveedor
            {
                Identificacion = "1790098765001",
                Nombre = "Distribuidora Avícola El Valle",
                Telefono = "0990002222",
                Direccion = "Santo Domingo",
                Activo = true
            });
        }
        await context.SaveChangesAsync();

        // Productos base
        var productosSeed = new List<Producto>
        {
            new() { Codigo = "RES-CANAL", Nombre = "Canal de Res", CategoriaId = catRes.Id, UnidadMedida = "lb", PrecioMinorista = 0, PrecioMayorista = 0, StockMinimo = 100, EsDerivado = false, Activo = true, Descripcion = "Canal completa para desposte" },
            new() { Codigo = "CER-CANAL", Nombre = "Canal de Cerdo", CategoriaId = catCerdo.Id, UnidadMedida = "lb", PrecioMinorista = 0, PrecioMayorista = 0, StockMinimo = 100, EsDerivado = false, Activo = true, Descripcion = "Canal completa para desposte" },
            new() { Codigo = "RES-LOMO", Nombre = "Lomo Fino de Res", CategoriaId = catRes.Id, UnidadMedida = "lb", PrecioMinorista = 4.50m, PrecioMayorista = 4.10m, StockMinimo = 30, EsDerivado = false, Activo = true, Descripcion = "Corte premium" },
            new() { Codigo = "CER-COSTI", Nombre = "Costilla de Cerdo", CategoriaId = catCerdo.Id, UnidadMedida = "lb", PrecioMinorista = 2.80m, PrecioMayorista = 2.50m, StockMinimo = 30, EsDerivado = false, Activo = true, Descripcion = "Costilla para venta" },
            new() { Codigo = "POL-PECH", Nombre = "Pechuga de Pollo", CategoriaId = catPollo.Id, UnidadMedida = "lb", PrecioMinorista = 2.20m, PrecioMayorista = 1.95m, StockMinimo = 40, EsDerivado = false, Activo = true, Descripcion = "Pechuga fresca" },
            new() { Codigo = "DER-LONG", Nombre = "Longaniza Especial", CategoriaId = catDerivados.Id, UnidadMedida = "lb", PrecioMinorista = 3.20m, PrecioMayorista = 2.90m, StockMinimo = 20, EsDerivado = true, Activo = true, Descripcion = "Embutido de producción" },
        };

        foreach (var p in productosSeed)
        {
            if (!await context.Productos.AnyAsync(x => x.Codigo == p.Codigo))
            {
                context.Productos.Add(p);
            }
        }
        await context.SaveChangesAsync();

        // Inventario inicial + movimientos (idempotente por referencia)
        var productos = await context.Productos.Where(p => productosSeed.Select(s => s.Codigo).Contains(p.Codigo)).ToListAsync();
        var now = DateTime.UtcNow;

        async Task EnsureInventarioAsync(string codigo, TipoBodega bodega, decimal cantidadInicial)
        {
            var producto = productos.First(p => p.Codigo == codigo);
            var inv = await context.Inventarios.FirstOrDefaultAsync(i =>
                i.SucursalId == sucursal.Id && i.ProductoId == producto.Id && i.TipoBodega == bodega);

            if (inv is null)
            {
                inv = new Inventario
                {
                    SucursalId = sucursal.Id,
                    ProductoId = producto.Id,
                    TipoBodega = bodega,
                    CantidadActual = cantidadInicial,
                    UltimaActualizacionUtc = now
                };
                context.Inventarios.Add(inv);
                await context.SaveChangesAsync();

                var refMovimiento = $"SEED-INV-{producto.Codigo}-{bodega}";
                var existeMovimiento = await context.MovimientosInventario.AnyAsync(m =>
                    m.SucursalId == sucursal.Id && m.ProductoId == producto.Id && m.Referencia == refMovimiento);
                if (!existeMovimiento)
                {
                    context.MovimientosInventario.Add(new MovimientoInventario
                    {
                        SucursalId = sucursal.Id,
                        ProductoId = producto.Id,
                        TipoBodega = bodega,
                        TipoMovimiento = "Entrada",
                        Cantidad = cantidadInicial,
                        StockAnterior = 0,
                        StockNuevo = cantidadInicial,
                        Referencia = refMovimiento,
                        UsuarioEmail = "seed@lacalidad.local",
                        FechaUtc = now
                    });
                    await context.SaveChangesAsync();
                }
            }
        }

        await EnsureInventarioAsync("RES-CANAL", TipoBodega.PorTratar, 500m);
        await EnsureInventarioAsync("CER-CANAL", TipoBodega.PorTratar, 350m);
        await EnsureInventarioAsync("RES-LOMO", TipoBodega.Venta, 60m);
        await EnsureInventarioAsync("CER-COSTI", TipoBodega.Venta, 45m);
        await EnsureInventarioAsync("POL-PECH", TipoBodega.Venta, 80m);
        await EnsureInventarioAsync("DER-LONG", TipoBodega.Venta, 25m);
        // Insumo disponible en bodega de Producción para la receta de ejemplo
        await EnsureInventarioAsync("CER-COSTI", TipoBodega.Produccion, 30m);

        // Clientes
        if (!await context.Clientes.AnyAsync(c => c.Identificacion == "9999999999999"))
        {
            context.Clientes.Add(new Cliente
            {
                Identificacion = "9999999999999",
                Nombre = "Consumidor Final",
                TipoCliente = TipoCliente.Minorista,
                EsConsumidorFinal = true,
                Activo = true
            });
        }
        if (!await context.Clientes.AnyAsync(c => c.Identificacion == "1790011122001"))
        {
            context.Clientes.Add(new Cliente
            {
                Identificacion = "1790011122001",
                Nombre = "Restaurante El Asadero",
                TipoCliente = TipoCliente.Mayorista,
                Telefono = "0987654321",
                Direccion = "Santo Domingo",
                EsConsumidorFinal = false,
                Activo = true
            });
        }
        await context.SaveChangesAsync();

        // Receta inicial de ejemplo
        var productoTerminado = await context.Productos.FirstOrDefaultAsync(p => p.Codigo == "DER-LONG");
        var insumo = await context.Productos.FirstOrDefaultAsync(p => p.Codigo == "CER-COSTI");
        if (productoTerminado != null && insumo != null)
        {
            var receta = await context.Recetas
                .Include(r => r.Detalles)
                .FirstOrDefaultAsync(r => r.Nombre == "Receta Longaniza Especial");
            if (receta is null)
            {
                receta = new Receta
                {
                    Nombre = "Receta Longaniza Especial",
                    ProductoTerminadoId = productoTerminado.Id,
                    RendimientoEsperado = 10.000m,
                    Activa = true,
                    Observaciones = "Receta base de ejemplo para producción de longaniza."
                };
                receta.Detalles.Add(new DetalleReceta
                {
                    ProductoInsumoId = insumo.Id,
                    CantidadRequerida = 12.000m
                });
                context.Recetas.Add(receta);
                await context.SaveChangesAsync();
            }
        }
    }
}
