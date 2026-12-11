using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LaCalidad.Web.Models;

public class Inventario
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

    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Cantidad actual")]
    public decimal CantidadActual { get; set; }

    [Display(Name = "Última actualización (UTC)")]
    public DateTime UltimaActualizacionUtc { get; set; } = DateTime.UtcNow;
}
