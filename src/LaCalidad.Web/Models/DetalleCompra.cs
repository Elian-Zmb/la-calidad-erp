using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LaCalidad.Web.Models;

public class DetalleCompra
{
    public int Id { get; set; }

    [Required]
    public int CompraId { get; set; }
    public Compra? Compra { get; set; }

    [Required]
    [Display(Name = "Producto")]
    public int ProductoId { get; set; }
    public Producto? Producto { get; set; }

    [Required]
    [Display(Name = "Bodega destino")]
    public TipoBodega TipoBodegaDestino { get; set; }

    [Range(0.001, 999999999999999.999)]
    [Column(TypeName = "decimal(18,3)")]
    public decimal Cantidad { get; set; }

    [Range(0, 9999999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Costo unitario")]
    public decimal CostoUnitario { get; set; }

    [Range(0, 9999999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Subtotal { get; set; }
}
