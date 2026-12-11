using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LaCalidad.Web.Models;

public class Receta
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Producto terminado")]
    public int ProductoTerminadoId { get; set; }
    [ValidateNever]
    public Producto? ProductoTerminado { get; set; }

    [Range(0.001, 999999999999999.999)]
    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Rendimiento esperado")]
    public decimal RendimientoEsperado { get; set; }

    public bool Activa { get; set; } = true;

    [StringLength(500)]
    public string? Observaciones { get; set; }

    [ValidateNever]
    public ICollection<DetalleReceta> Detalles { get; set; } = new List<DetalleReceta>();
    [ValidateNever]
    public ICollection<LoteProduccion> Lotes { get; set; } = new List<LoteProduccion>();
}
