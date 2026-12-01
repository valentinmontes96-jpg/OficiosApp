using OficiosApp.Shared.Dtos.Zonas;

namespace OficiosApp.Web.Services;

public interface IZonaService
{
    Task<List<ProvinciaResponseDto>> ObtenerProvinciasAsync();
    Task<List<ZonaResponseDto>> ObtenerTodasAsync(bool soloActivas = false);
    Task<(bool Exito, string? Error)> CrearAsync(CrearZonaDto dto);
    Task<(bool Exito, string? Error)> ActualizarAsync(int id, ActualizarZonaDto dto);
    Task<bool> EliminarAsync(int id);
}