using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LaCalidad.Web.Models;

public class MovimientoInventario
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Sucursal")]
    public int SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }

    [Required]
    [Display(Name = "Producto")]
    public int ProductoId { get; set; }
    public Producto? Producto { get; set; }

    [Required]
    [Display(Name = "Bodega")]
    public TipoBodega TipoBodega { get; set; }

    [Required]
    [StringLength(20)]
    [Display(Name = "Tipo de movimiento")]
    public string TipoMovimiento { get; set; } = string.Empty; // Entrada, Salida, Ajuste, Transferencia

    [Column(TypeName = "decimal(18,3)")]
    public decimal Cantidad { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Stock anterior")]
    public decimal StockAnterior { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Stock nuevo")]
    public decimal StockNuevo { get; set; }

    [StringLength(100)]
    public string? Referencia { get; set; }

    [StringLength(256)]
    [Display(Name = "Usuario")]
    public string? UsuarioEmail { get; set; }

    [Display(Name = "Fecha (UTC)")]
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
}
