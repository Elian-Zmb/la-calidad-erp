namespace LaCalidad.Web.Services;

public interface IUserSessionService
{
    int? GetSucursalActivaId();
    void SetSucursalActivaId(int? sucursalId);

    string? GetCarritoVentaJson();
    void SetCarritoVentaJson(string? carritoJson);

    string? GetPreferenciasNavegacionJson();
    void SetPreferenciasNavegacionJson(string? preferenciasJson);

    string? GetBorradorOperacionJson();
    void SetBorradorOperacionJson(string? borradorJson);

    int? GetUltimaVentaId();
    void SetUltimaVentaId(int? ventaId);

    void LimpiarSesionOperativa();
}
