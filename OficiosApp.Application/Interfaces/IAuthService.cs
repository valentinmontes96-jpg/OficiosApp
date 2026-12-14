using OficiosApp.Shared.Dtos;
using OficiosApp.Shared.Dtos.Auth;
using OficiosApp.Shared.Dtos.Auth.Login.Request;
using OficiosApp.Shared.Dtos.Auth.Recuperacion;
using OficiosApp.Shared.Dtos.Auth.Register.Request;
using OficiosApp.Shared.Dtos.Base;

namespace OficiosApp.Application.Interfaces;

public interface IAuthService
{
    Task<BaseResponse<AuthResponseDto>> RegistrarAsync(RegisterRequestDto dto);
    Task<BaseResponse<AuthResponseDto>> LoginAsync(LoginRequestDto dto);
    Task<BaseResponse<string>> SolicitarRecuperacionClaveAsync(SolicitarRecuperacionDto dto);
    Task<BaseResponse<bool>> RestablecerClaveAsync(RestablecerClaveDto dto);
}