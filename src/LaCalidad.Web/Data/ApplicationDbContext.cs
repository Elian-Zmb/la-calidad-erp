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
    }
}
