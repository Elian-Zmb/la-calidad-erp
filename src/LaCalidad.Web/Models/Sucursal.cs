using System.ComponentModel.DataAnnotations;

namespace LaCalidad.Web.Models;

public class Sucursal
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Direccion { get; set; }

    [StringLength(30)]
    public string? Telefono { get; set; }

    public bool Activa { get; set; } = true;

    public ICollection<Inventario> Inventarios { get; set; } = new List<Inventario>();
    public ICollection<MovimientoInventario> MovimientosInventario { get; set; } = new List<MovimientoInventario>();
    public ICollection<Compra> Compras { get; set; } = new List<Compra>();
    public ICollection<Desposte> Despostes { get; set; } = new List<Desposte>();
}
