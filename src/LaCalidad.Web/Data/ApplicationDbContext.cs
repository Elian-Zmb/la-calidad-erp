using LaCalidad.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace LaCalidad.Web.Data;

/// <summary>
/// DbContext principal del dominio de LaCalidad ERP.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Sucursal> Sucursales => Set<Sucursal>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Inventario> Inventarios => Set<Inventario>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Compra> Compras => Set<Compra>();
    public DbSet<DetalleCompra> DetallesCompra => Set<DetalleCompra>();
    public DbSet<Desposte> Despostes => Set<Desposte>();
    public DbSet<DetalleDesposte> DetallesDesposte => Set<DetalleDesposte>();

    // Incremento 1.3
    public DbSet<Receta> Recetas => Set<Receta>();
    public DbSet<DetalleReceta> DetallesReceta => Set<DetalleReceta>();
    public DbSet<LoteProduccion> LotesProduccion => Set<LoteProduccion>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<DetalleVenta> DetallesVenta => Set<DetalleVenta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Precisión decimal (montos 18,2 / pesos-cantidades 18,3)
        modelBuilder.Entity<Producto>().Property(p => p.PrecioMinorista).HasPrecision(18, 2);
        modelBuilder.Entity<Producto>().Property(p => p.PrecioMayorista).HasPrecision(18, 2);
        modelBuilder.Entity<Producto>().Property(p => p.StockMinimo).HasPrecision(18, 3);

        modelBuilder.Entity<Inventario>().Property(i => i.CantidadActual).HasPrecision(18, 3);

        modelBuilder.Entity<MovimientoInventario>().Property(m => m.Cantidad).HasPrecision(18, 3);
        modelBuilder.Entity<MovimientoInventario>().Property(m => m.StockAnterior).HasPrecision(18, 3);
        modelBuilder.Entity<MovimientoInventario>().Property(m => m.StockNuevo).HasPrecision(18, 3);

        modelBuilder.Entity<Compra>().Property(c => c.Total).HasPrecision(18, 2);
        modelBuilder.Entity<DetalleCompra>().Property(d => d.Cantidad).HasPrecision(18, 3);
        modelBuilder.Entity<DetalleCompra>().Property(d => d.CostoUnitario).HasPrecision(18, 2);
        modelBuilder.Entity<DetalleCompra>().Property(d => d.Subtotal).HasPrecision(18, 2);

        modelBuilder.Entity<Desposte>().Property(d => d.PesoOrigen).HasPrecision(18, 3);
        modelBuilder.Entity<Desposte>().Property(d => d.PesoMerma).HasPrecision(18, 3);
        modelBuilder.Entity<DetalleDesposte>().Property(d => d.PesoObtenido).HasPrecision(18, 3);

        modelBuilder.Entity<Receta>().Property(r => r.RendimientoEsperado).HasPrecision(18, 3);
        modelBuilder.Entity<DetalleReceta>().Property(d => d.CantidadRequerida).HasPrecision(18, 3);
        modelBuilder.Entity<LoteProduccion>().Property(l => l.FactorEscala).HasPrecision(18, 3);
        modelBuilder.Entity<LoteProduccion>().Property(l => l.CantidadProducida).HasPrecision(18, 3);
        modelBuilder.Entity<LoteProduccion>().Property(l => l.CostoTotalEstimado).HasPrecision(18, 2);
        modelBuilder.Entity<LoteProduccion>().Property(l => l.CostoUnitario).HasPrecision(18, 2);

        modelBuilder.Entity<Venta>().Property(v => v.Total).HasPrecision(18, 2);
        modelBuilder.Entity<DetalleVenta>().Property(d => d.Cantidad).HasPrecision(18, 3);
        modelBuilder.Entity<DetalleVenta>().Property(d => d.PrecioUnitario).HasPrecision(18, 2);
        modelBuilder.Entity<DetalleVenta>().Property(d => d.Subtotal).HasPrecision(18, 2);

        // Índices
        modelBuilder.Entity<Producto>()
            .HasIndex(p => p.Codigo)
            .IsUnique();
        modelBuilder.Entity<Producto>()
            .HasIndex(p => p.Nombre);

        modelBuilder.Entity<Inventario>()
            .HasIndex(i => new { i.SucursalId, i.ProductoId, i.TipoBodega })
            .IsUnique();

        modelBuilder.Entity<MovimientoInventario>()
            .HasIndex(m => new { m.SucursalId, m.FechaUtc });
        modelBuilder.Entity<MovimientoInventario>()
            .HasIndex(m => new { m.ProductoId, m.FechaUtc });

        modelBuilder.Entity<Compra>()
            .HasIndex(c => new { c.SucursalId, c.FechaUtc });
        modelBuilder.Entity<Desposte>()
            .HasIndex(d => new { d.SucursalId, d.FechaUtc });

        modelBuilder.Entity<Cliente>()
            .HasIndex(c => c.Identificacion)
            .IsUnique();
        modelBuilder.Entity<Cliente>()
            .HasIndex(c => c.Nombre);

        modelBuilder.Entity<LoteProduccion>()
            .HasIndex(l => l.CodigoLote)
            .IsUnique();
        modelBuilder.Entity<LoteProduccion>()
            .HasIndex(l => new { l.SucursalId, l.FechaUtc });

        modelBuilder.Entity<Venta>()
            .HasIndex(v => v.NumeroComprobante)
            .IsUnique();
        modelBuilder.Entity<Venta>()
            .HasIndex(v => new { v.SucursalId, v.FechaUtc });
        modelBuilder.Entity<Venta>()
            .HasIndex(v => new { v.ClienteId, v.FechaUtc });

        modelBuilder.Entity<DetalleVenta>()
            .HasIndex(d => d.VentaId);
        modelBuilder.Entity<DetalleVenta>()
            .HasIndex(d => d.ProductoId);

        // Relaciones y DeleteBehavior.Restrict para proteger integridad histórica
        modelBuilder.Entity<Producto>()
            .HasOne(p => p.Categoria)
            .WithMany(c => c.Productos)
            .HasForeignKey(p => p.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Inventario>()
            .HasOne(i => i.Sucursal)
            .WithMany(s => s.Inventarios)
            .HasForeignKey(i => i.SucursalId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Inventario>()
            .HasOne(i => i.Producto)
            .WithMany(p => p.Inventarios)
            .HasForeignKey(i => i.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MovimientoInventario>()
            .HasOne(m => m.Sucursal)
            .WithMany(s => s.MovimientosInventario)
            .HasForeignKey(m => m.SucursalId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MovimientoInventario>()
            .HasOne(m => m.Producto)
            .WithMany(p => p.MovimientosInventario)
            .HasForeignKey(m => m.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Compra>()
            .HasOne(c => c.Sucursal)
            .WithMany(s => s.Compras)
            .HasForeignKey(c => c.SucursalId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Compra>()
            .HasOne(c => c.Proveedor)
            .WithMany(p => p.Compras)
            .HasForeignKey(c => c.ProveedorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DetalleCompra>()
            .HasOne(d => d.Compra)
            .WithMany(c => c.Detalles)
            .HasForeignKey(d => d.CompraId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DetalleCompra>()
            .HasOne(d => d.Producto)
            .WithMany(p => p.DetallesCompra)
            .HasForeignKey(d => d.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Desposte>()
            .HasOne(d => d.Sucursal)
            .WithMany(s => s.Despostes)
            .HasForeignKey(d => d.SucursalId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Desposte>()
            .HasOne(d => d.ProductoOrigen)
            .WithMany(p => p.DespostesComoOrigen)
            .HasForeignKey(d => d.ProductoOrigenId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DetalleDesposte>()
            .HasOne(d => d.Desposte)
            .WithMany(x => x.Detalles)
            .HasForeignKey(d => d.DesposteId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DetalleDesposte>()
            .HasOne(d => d.ProductoDestino)
            .WithMany(p => p.DespostesComoDestino)
            .HasForeignKey(d => d.ProductoDestinoId)
            .OnDelete(DeleteBehavior.Restrict);

        // Recetas / Producción
        modelBuilder.Entity<Receta>()
            .HasOne(r => r.ProductoTerminado)
            .WithMany()
            .HasForeignKey(r => r.ProductoTerminadoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DetalleReceta>()
            .HasOne(d => d.Receta)
            .WithMany(r => r.Detalles)
            .HasForeignKey(d => d.RecetaId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DetalleReceta>()
            .HasOne(d => d.ProductoInsumo)
            .WithMany()
            .HasForeignKey(d => d.ProductoInsumoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<LoteProduccion>()
            .HasOne(l => l.Sucursal)
            .WithMany()
            .HasForeignKey(l => l.SucursalId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LoteProduccion>()
            .HasOne(l => l.Receta)
            .WithMany(r => r.Lotes)
            .HasForeignKey(l => l.RecetaId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ventas / Clientes
        modelBuilder.Entity<Venta>()
            .HasOne(v => v.Sucursal)
            .WithMany()
            .HasForeignKey(v => v.SucursalId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Venta>()
            .HasOne(v => v.Cliente)
            .WithMany(c => c.Ventas)
            .HasForeignKey(v => v.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DetalleVenta>()
            .HasOne(d => d.Venta)
            .WithMany(v => v.Detalles)
            .HasForeignKey(d => d.VentaId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DetalleVenta>()
            .HasOne(d => d.Producto)
            .WithMany()
            .HasForeignKey(d => d.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
