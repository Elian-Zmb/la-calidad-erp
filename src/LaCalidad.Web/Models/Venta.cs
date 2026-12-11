using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LaCalidad.Web.Models;

public class Venta
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Sucursal")]
    public int SucursalId { get; set; }
    [ValidateNever]
    public Sucursal? Sucursal { get; set; }

    [Required]
    [Display(Name = "Cliente")]
    public int ClienteId { get; set; }
    [ValidateNever]
    public Cliente? Cliente { get; set; }

    [StringLength(30)]
    [Display(Name = "N° comprobante")]
    public string NumeroComprobante { get; set; } = string.Empty;

    [Display(Name = "Fecha (UTC)")]
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;

    [Range(0, 9999999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    [StringLength(500)]
    public string? Observaciones { get; set; }

    [StringLength(256)]
    [Display(Name = "Usuario")]
    public string? UsuarioEmail { get; set; }

    [ValidateNever]
    public ICollection<DetalleVenta> Detalles { get; set; } = new List<DetalleVenta>();
}
