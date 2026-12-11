using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LaCalidad.Web.Models;

public class DetalleDesposte
{
    public int Id { get; set; }

    [Required]
    public int DesposteId { get; set; }
    public Desposte? Desposte { get; set; }

    [Required]
    [Display(Name = "Producto destino")]
    public int ProductoDestinoId { get; set; }
    public Producto? ProductoDestino { get; set; }

    [Required]
    [Display(Name = "Bodega destino")]
    public TipoBodega TipoBodegaDestino { get; set; } // Venta o Produccion

    [Range(0.001, 999999999999999.999)]
    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Peso obtenido")]
    public decimal PesoObtenido { get; set; }
}
