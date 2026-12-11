using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LaCalidad.Web.Models;

public class DetalleVenta : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    public int VentaId { get; set; }
    [ValidateNever]
    public Venta? Venta { get; set; }

    [Display(Name = "Producto")]
    public int? ProductoId { get; set; }
    [ValidateNever]
    public Producto? Producto { get; set; }

    [StringLength(200)]
    [Display(Name = "Descripción servicio")]
    public string? DescripcionServicio { get; set; }

    [Range(0.001, 999999999999999.999)]
    [Column(TypeName = "decimal(18,3)")]
    public decimal Cantidad { get; set; }

    [Range(0, 9999999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Precio unitario")]
    public decimal PrecioUnitario { get; set; }

    [Range(0, 9999999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Subtotal { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ProductoId is null && string.IsNullOrWhiteSpace(DescripcionServicio))
        {
            yield return new ValidationResult(
                "La descripción del servicio es obligatoria cuando no se selecciona un producto.",
                new[] { nameof(DescripcionServicio) });
        }
    }
}
