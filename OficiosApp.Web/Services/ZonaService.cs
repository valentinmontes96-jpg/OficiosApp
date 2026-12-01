using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Authorization;
using OficiosApp.Shared.Dtos.Base;
using OficiosApp.Shared.Dtos.Zonas;

namespace OficiosApp.Web.Services;

public class ZonaService : IZonaService
{
    private readonly HttpClient _http;
    private readonly AuthenticationStateProvider _authStateProvider;

    public ZonaService(HttpClient http, AuthenticationStateProvider authStateProvider)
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

    public async Task<List<ProvinciaResponseDto>> ObtenerProvinciasAsync()
    {
        try
        {
            var response = await _http.GetFromJsonAsync<BaseResponse<List<ProvinciaResponseDto>>>("api/Zonas/provincias");
            if (response != null && response.Success && response.Data != null && response.Data.Count > 0)
            {
                return response.Data;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al consultar provincias: {ex.Message}");
        }

        return CatalogoArgentina.ObtenerProvinciasFallback();
    }

    public async Task<List<ZonaResponseDto>> ObtenerTodasAsync(bool soloActivas = false)
    {
        try
        {
            await PrepararHeaderAutenticacionAsync();
            var response = await _http.GetFromJsonAsync<BaseResponse<List<ZonaResponseDto>>>($"api/Zonas?soloActivas={soloActivas}");
            if (response != null && response.Success && response.Data != null)
            {
                var lista = response.Data;
                if (lista.Any(z => string.IsNullOrWhiteSpace(z.Provincia)))
                {
                    var provincias = await ObtenerProvinciasAsync();
                    CatalogoArgentina.EnriquecerZonasSinProvincia(lista, provincias);
                }
                return lista;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al consultar ciudades: {ex.Message}");
        }

        return new List<ZonaResponseDto>();
    }

    public async Task<(bool Exito, string? Error)> CrearAsync(CrearZonaDto dto)
    {
        try
        {
            await PrepararHeaderAutenticacionAsync();
            var response = await _http.PostAsJsonAsync("api/Zonas", dto);
            return await ProcesarRespuestaAsync(response);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al crear ciudad: {ex.Message}");
            return (false, null);
        }
    }

    public async Task<(bool Exito, string? Error)> ActualizarAsync(int id, ActualizarZonaDto dto)
    {
        try
        {
            await PrepararHeaderAutenticacionAsync();
            var response = await _http.PutAsJsonAsync($"api/Zonas/{id}", dto);
            return await ProcesarRespuestaAsync(response);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al actualizar ciudad {id}: {ex.Message}");
            return (false, null);
        }
    }

    public async Task<bool> EliminarAsync(int id)
    {
        try
        {
            await PrepararHeaderAutenticacionAsync();
            var response = await _http.DeleteAsync($"api/Zonas/{id}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al eliminar ciudad {id}: {ex.Message}");
            return false;
        }
    }

    private static async Task<(bool Exito, string? Error)> ProcesarRespuestaAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return (true, null);

        // La API devuelve BaseResponse con ErrorMessage (ej. ciudad duplicada)
        try
        {
            var cuerpo = await response.Content.ReadFromJsonAsync<BaseResponse<object>>();
            if (!string.IsNullOrWhiteSpace(cuerpo?.ErrorMessage))
                return (false, cuerpo.ErrorMessage);
        }
        catch
        {
            // Respuesta sin formato BaseResponse (ej. 400 de validación o 404)
        }

        return (false, null);
    }
}