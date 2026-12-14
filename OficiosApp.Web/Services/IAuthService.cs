using OficiosApp.Shared.Dtos.Auth;
using OficiosApp.Shared.Dtos.Auth.Login.Request;
using OficiosApp.Shared.Dtos.Auth.Recuperacion;
using OficiosApp.Shared.Dtos.Auth.Register.Request;

namespace OficiosApp.Web.Services;

public interface IAuthService
{
    Task<AuthResponseDto?> LoginAsync(LoginRequestDto loginDto);
    Task<bool> RegisterAsync(RegisterRequestDto registroDto);
    Task<(bool Exito, string Mensaje)> SolicitarRecuperacionClaveAsync(string email);
    Task<(bool Exito, string Mensaje)> RestablecerClaveAsync(RestablecerClaveDto dto);
}