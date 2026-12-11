using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LaCalidad.Web.Models;

public class DetalleReceta
{
    public int Id { get; set; }

    [Required]
    public int RecetaId { get; set; }
    [ValidateNever]
    public Receta? Receta { get; set; }

    [Required]
    [Display(Name = "Insumo")]
    public int ProductoInsumoId { get; set; }
    [ValidateNever]
    public Producto? ProductoInsumo { get; set; }

    [Range(0.001, 999999999999999.999)]
    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Cantidad requerida")]
    public decimal CantidadRequerida { get; set; }
}
