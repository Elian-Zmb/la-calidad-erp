using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LaCalidad.Web.Models;

public class Desposte
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Sucursal")]
    public int SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }

    [Required]
    [Display(Name = "Producto origen (Por Tratar)")]
    public int ProductoOrigenId { get; set; }
    public Producto? ProductoOrigen { get; set; }

    [Range(0.001, 999999999999999.999)]
    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Peso origen")]
    public decimal PesoOrigen { get; set; }

    [Range(0, 999999999999999.999)]
    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Peso merma")]
    public decimal PesoMerma { get; set; }

    [Display(Name = "Fecha (UTC)")]
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;

    [StringLength(500)]
    public string? Observaciones { get; set; }

    [StringLength(256)]
    [Display(Name = "Usuario")]
    public string? UsuarioEmail { get; set; }

    public ICollection<DetalleDesposte> Detalles { get; set; } = new List<DetalleDesposte>();
}
