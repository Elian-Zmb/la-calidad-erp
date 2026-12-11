using System.ComponentModel.DataAnnotations;

namespace LaCalidad.Web.Models;

public class Cliente
{
    public int Id { get; set; }

    [Required(ErrorMessage = "La identificación es obligatoria.")]
    [StringLength(20)]
    [Display(Name = "Identificación (RUC/Cédula)")]
    public string Identificacion { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Tipo de cliente")]
    public TipoCliente TipoCliente { get; set; } = TipoCliente.Minorista;

    [StringLength(30)]
    [Display(Name = "Teléfono")]
    public string? Telefono { get; set; }

    [StringLength(250)]
    [Display(Name = "Dirección")]
    public string? Direccion { get; set; }

    [Display(Name = "Es consumidor final")]
    public bool EsConsumidorFinal { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
}
