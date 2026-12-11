using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LaCalidad.Web.Models;

public class DetalleReceta
{
    public int Id { get; set; }

    [Required]
    public int RecetaId { get; set; }
    public Receta? Receta { get; set; }

    [Required]
    [Display(Name = "Insumo")]
    public int ProductoInsumoId { get; set; }
    public Producto? ProductoInsumo { get; set; }

    [Range(0.001, 999999999999999.999)]
    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Cantidad requerida")]
    public decimal CantidadRequerida { get; set; }
}
