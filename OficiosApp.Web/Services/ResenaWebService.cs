using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Authorization;
using OficiosApp.Shared.Dtos.Base;
using OficiosApp.Shared.Dtos.Resenas;

namespace OficiosApp.Web.Services;

public class ResenaWebService : IResenaWebService
{
    private readonly HttpClient _http;
    private readonly AuthenticationStateProvider _authStateProvider;

    public ResenaWebService(HttpClient http, AuthenticationStateProvider authStateProvider)
    {
        _http = http;
        _authStateProvider = authStateProvider;
    }

    private async Task PrepararHeaderAutenticacionAsync()
    {
        if (_authStateProvider is CustomAuthStateProvider customAuth)
        {
            var token = await customAuth.GetTokenAsync();
            if (!string.IsNullOrWhiteSpace(token))
            {
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }
    }

    public async Task<List<ResenaResponseDto>> ObtenerTodasAsync()
    {
        try
        {
            await PrepararHeaderAutenticacionAsync();
            var response = await _http.GetFromJsonAsync<BaseResponse<List<ResenaResponseDto>>>("api/Resenas");
            if (response != null && response.Success && response.Data != null)
            {
                return response.Data;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al obtener todas las reseñas: {ex.Message}");
        }

        return new List<ResenaResponseDto>();
    }

    public async Task<List<ResenaResponseDto>> ObtenerPorProfesionalAsync(int idUsuarioProfesional)
    {
        try
        {
            await PrepararHeaderAutenticacionAsync();
            var response = await _http.GetFromJsonAsync<BaseResponse<List<ResenaResponseDto>>>($"api/Resenas/profesional/{idUsuarioProfesional}");
            if (response != null && response.Success && response.Data != null)
            {
                return response.Data;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al obtener reseñas del profesional {idUsuarioProfesional}: {ex.Message}");
        }

        return new List<ResenaResponseDto>();
    }

    public async Task<bool> EliminarAsync(int idResena)
    {
        try
        {
            await PrepararHeaderAutenticacionAsync();
            var response = await _http.DeleteAsync($"api/Resenas/{idResena}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al eliminar reseña {idResena}: {ex.Message}");
            return false;
        }
    }
}

