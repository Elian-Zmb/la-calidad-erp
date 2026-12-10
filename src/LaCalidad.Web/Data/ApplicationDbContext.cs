using Microsoft.EntityFrameworkCore;

namespace LaCalidad.Web.Data;

/// <summary>
/// DbContext principal del dominio de LaCalidad ERP.
/// Vacío por ahora; aquí se registrarán las entidades del dominio en el siguiente paso.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }
}
