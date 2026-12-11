using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LaCalidad.Web.Models;

public class Producto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(30)]
    [Display(Name = "Código")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(400)]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [Required(ErrorMessage = "La categoría es obligatoria.")]
    [Display(Name = "Categoría")]
    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    [Required(ErrorMessage = "La unidad de medida es obligatoria.")]
    [StringLength(20)]
    [Display(Name = "Unidad de medida")]
    public string UnidadMedida { get; set; } = "lb";

    [Range(0, 9999999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Precio minorista")]
    public decimal PrecioMinorista { get; set; }

    [Range(0, 9999999999999999.99)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Precio mayorista")]
    public decimal PrecioMayorista { get; set; }

    [Range(0, 999999999999999.999)]
    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Stock mínimo")]
    public decimal StockMinimo { get; set; }

    [Display(Name = "Es derivado")]
    public bool EsDerivado { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<Inventario> Inventarios { get; set; } = new List<Inventario>();
    public ICollection<MovimientoInventario> MovimientosInventario { get; set; } = new List<MovimientoInventario>();
    public ICollection<DetalleCompra> DetallesCompra { get; set; } = new List<DetalleCompra>();
    public ICollection<Desposte> DespostesComoOrigen { get; set; } = new List<Desposte>();
    public ICollection<DetalleDesposte> DespostesComoDestino { get; set; } = new List<DetalleDesposte>();
}
