using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LaCalidad.Web.Models;

public class LoteProduccion
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Sucursal")]
    public int SucursalId { get; set; }
    [ValidateNever]
    public Sucursal? Sucursal { get; set; }

    [Required]
    [Display(Name = "Receta")]
    public int RecetaId { get; set; }
    [ValidateNever]
    public Receta? Receta { get; set; }

    [Required]
    [StringLength(40)]
    [Display(Name = "Código de lote")]
    public string CodigoLote { get; set; } = string.Empty;

    [Range(0.001, 999999999999999.999)]
    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Factor de escala")]
    public decimal FactorEscala { get; set; } = 1m;

    [Range(0.001, 999999999999999.999)]
    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Cantidad producida")]
    public decimal CantidadProducida { get; set; }

    [Range(0, 9999999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Costo total estimado")]
    public decimal CostoTotalEstimado { get; set; }

    [Range(0, 9999999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Costo unitario")]
    public decimal CostoUnitario { get; set; }

    [Display(Name = "Fecha (UTC)")]
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;

    [StringLength(256)]
    [Display(Name = "Usuario")]
    public string? UsuarioEmail { get; set; }

    [StringLength(500)]
    public string? Observaciones { get; set; }
}
