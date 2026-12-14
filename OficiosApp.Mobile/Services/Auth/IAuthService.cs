using OficiosApp.Shared.Dtos.Auth.Login.Request;
using OficiosApp.Shared.Dtos.Auth.Recuperacion;
using OficiosApp.Shared.Dtos.Auth.Register.Request;

namespace OficiosApp.Mobile.Services;

public interface IAuthService
{
    Task<bool> LoginAsync(LoginRequestDto loginDto);
    Task<(bool Exito, string Mensaje)> RegisterAsync(RegisterRequestDto registerDto);
    Task<(bool Exito, string Mensaje)> SolicitarRecuperacionClaveAsync(string email);
    Task<(bool Exito, string Mensaje)> RestablecerClaveAsync(RestablecerClaveDto dto);
    Task LogoutAsync();
    Task<bool> IsAuthenticatedAsync();
    Task<int?> ObtenerIdRolAsync();
    Task<int?> ObtenerIdUsuarioAsync();
    Task<string?> ObtenerNombreUsuarioAsync();
    Task<string> ObtenerRutaHomePorRolAsync();
}