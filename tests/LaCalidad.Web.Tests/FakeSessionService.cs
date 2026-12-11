using LaCalidad.Web.Services;

namespace LaCalidad.Web.Tests;

internal sealed class FakeSessionService : IUserSessionService
{
    public int? SucursalActivaId { get; set; }
    public string? CarritoVentaJson { get; set; }
    public string? PreferenciasNavegacionJson { get; set; }
    public string? BorradorOperacionJson { get; set; }
    public int? UltimaVentaId { get; set; }

    public int? GetSucursalActivaId() => SucursalActivaId;
    public void SetSucursalActivaId(int? sucursalId) => SucursalActivaId = sucursalId;
    public string? GetCarritoVentaJson() => CarritoVentaJson;
    public void SetCarritoVentaJson(string? carritoJson) => CarritoVentaJson = carritoJson;
    public string? GetPreferenciasNavegacionJson() => PreferenciasNavegacionJson;
    public void SetPreferenciasNavegacionJson(string? preferenciasJson) => PreferenciasNavegacionJson = preferenciasJson;
    public string? GetBorradorOperacionJson() => BorradorOperacionJson;
    public void SetBorradorOperacionJson(string? borradorJson) => BorradorOperacionJson = borradorJson;
    public int? GetUltimaVentaId() => UltimaVentaId;
    public void SetUltimaVentaId(int? ventaId) => UltimaVentaId = ventaId;
    public void LimpiarSesionOperativa()
    {
        SucursalActivaId = null; CarritoVentaJson = null; PreferenciasNavegacionJson = null; BorradorOperacionJson = null; UltimaVentaId = null;
    }
}
