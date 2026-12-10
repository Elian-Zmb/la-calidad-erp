namespace LaCalidad.Web.Services;

/// <summary>
/// Servicio tipado para leer/escribir datos acordados en ISession.
/// Claves: SucursalActivaId, CarritoVenta, PreferenciasNavegacion, BorradorOperacion, UltimaVentaId.
/// </summary>
public class UserSessionService : IUserSessionService
{
    private const string SucursalActivaIdKey = "Session:SucursalActivaId";
    private const string CarritoVentaKey = "Session:CarritoVenta";
    private const string PreferenciasNavegacionKey = "Session:PreferenciasNavegacion";
    private const string BorradorOperacionKey = "Session:BorradorOperacion";
    private const string UltimaVentaIdKey = "Session:UltimaVentaId";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public UserSessionService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ISession Session => _httpContextAccessor.HttpContext?.Session
        ?? throw new InvalidOperationException("No hay una sesión activa en el contexto HTTP actual.");

    public int? GetSucursalActivaId() => Session.GetInt32(SucursalActivaIdKey);

    public void SetSucursalActivaId(int? sucursalId)
    {
        if (sucursalId.HasValue)
            Session.SetInt32(SucursalActivaIdKey, sucursalId.Value);
        else
            Session.Remove(SucursalActivaIdKey);
    }

    public string? GetCarritoVentaJson() => Session.GetString(CarritoVentaKey);

    public void SetCarritoVentaJson(string? carritoJson)
    {
        if (string.IsNullOrWhiteSpace(carritoJson))
            Session.Remove(CarritoVentaKey);
        else
            Session.SetString(CarritoVentaKey, carritoJson);
    }

    public string? GetPreferenciasNavegacionJson() => Session.GetString(PreferenciasNavegacionKey);

    public void SetPreferenciasNavegacionJson(string? preferenciasJson)
    {
        if (string.IsNullOrWhiteSpace(preferenciasJson))
            Session.Remove(PreferenciasNavegacionKey);
        else
            Session.SetString(PreferenciasNavegacionKey, preferenciasJson);
    }

    public string? GetBorradorOperacionJson() => Session.GetString(BorradorOperacionKey);

    public void SetBorradorOperacionJson(string? borradorJson)
    {
        if (string.IsNullOrWhiteSpace(borradorJson))
            Session.Remove(BorradorOperacionKey);
        else
            Session.SetString(BorradorOperacionKey, borradorJson);
    }

    public int? GetUltimaVentaId() => Session.GetInt32(UltimaVentaIdKey);

    public void SetUltimaVentaId(int? ventaId)
    {
        if (ventaId.HasValue)
            Session.SetInt32(UltimaVentaIdKey, ventaId.Value);
        else
            Session.Remove(UltimaVentaIdKey);
    }

    public void LimpiarSesionOperativa()
    {
        Session.Remove(SucursalActivaIdKey);
        Session.Remove(CarritoVentaKey);
        Session.Remove(BorradorOperacionKey);
        Session.Remove(UltimaVentaIdKey);
        // PreferenciasNavegacion se conserva intencionalmente.
    }
}
