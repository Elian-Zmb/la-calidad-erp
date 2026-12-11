using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LaCalidad.Web.Models;

public class Compra
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Sucursal")]
    public int SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }

    [Required]
    [Display(Name = "Proveedor")]
    public int ProveedorId { get; set; }
    public Proveedor? Proveedor { get; set; }

    [StringLength(50)]
    [Display(Name = "N° comprobante")]
    public string? NumeroComprobante { get; set; }

    [Display(Name = "Fecha (UTC)")]
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 9999999999999999.99)]
    public decimal Total { get; set; }

    [StringLength(500)]
    public string? Observaciones { get; set; }

    [StringLength(256)]
    [Display(Name = "Usuario")]
    public string? UsuarioEmail { get; set; }

    public ICollection<DetalleCompra> Detalles { get; set; } = new List<DetalleCompra>();
}
