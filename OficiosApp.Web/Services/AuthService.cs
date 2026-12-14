using OficiosApp.Shared.Dtos.Auth;
using OficiosApp.Shared.Dtos.Auth.Login.Request;
using OficiosApp.Shared.Dtos.Auth.Recuperacion;
using OficiosApp.Shared.Dtos.Auth.Register.Request;
using OficiosApp.Shared.Dtos.Base;
using System.Net.Http.Json;

namespace OficiosApp.Web.Services;

public class AuthService : IAuthService
{
    private readonly HttpClient _http;

    public AuthService(HttpClient http)
    {
        _http = http;
    }

    public async Task<AuthResponseDto?> LoginAsync(LoginRequestDto loginDto)
    {
        var response = await _http.PostAsJsonAsync("api/Auth/login", loginDto);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var baseResponse = await response.Content.ReadFromJsonAsync<BaseResponse<AuthResponseDto>>();
        
        if (baseResponse != null && baseResponse.Success)
        {
            return baseResponse.Data;
        }

        return null;
    }

    public async Task<bool> RegisterAsync(RegisterRequestDto registroDto)
    {
        var response = await _http.PostAsJsonAsync("api/Auth/registro", registroDto);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"Error al registrar: {errorBody}");
            return false;
        }

        return true;
    }

    public async Task<(bool Exito, string Mensaje)> SolicitarRecuperacionClaveAsync(string email)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/Auth/olvide-clave", new SolicitarRecuperacionDto { Email = email.Trim() });
            var resultado = await response.Content.ReadFromJsonAsync<BaseResponse<string>>();

            if (response.IsSuccessStatusCode && resultado?.Success == true)
                return (true, resultado.Data ?? "Si el correo está registrado, enviamos un código de 6 dígitos.");

            return (false, resultado?.ErrorMessage ?? "No se pudo procesar la solicitud.");
        }
        catch (Exception ex)
        {
            return (false, "No se pudo conectar con el servidor: " + ex.Message);
        }
    }

    public async Task<(bool Exito, string Mensaje)> RestablecerClaveAsync(RestablecerClaveDto dto)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/Auth/restablecer-clave", dto);
            var resultado = await response.Content.ReadFromJsonAsync<BaseResponse<bool>>();

            if (response.IsSuccessStatusCode && resultado?.Success == true)
                return (true, "¡Contraseña restablecida con éxito! Ya podés iniciar sesión.");

            return (false, resultado?.ErrorMessage ?? "No se pudo cambiar la contraseña.");
        }
        catch (Exception ex)
        {
            return (false, "No se pudo conectar con el servidor: " + ex.Message);
        }
    }
}