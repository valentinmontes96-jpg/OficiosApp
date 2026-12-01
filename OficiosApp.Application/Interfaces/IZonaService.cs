using OficiosApp.Shared.Dtos;
using OficiosApp.Shared.Dtos.Base;
using OficiosApp.Shared.Dtos.Zonas;

namespace OficiosApp.Application.Interfaces;

public interface IZonaService
{
    Task<BaseResponse<IEnumerable<ProvinciaResponseDto>>> ObtenerProvinciasAsync();
    Task<BaseResponse<IEnumerable<ZonaResponseDto>>> ObtenerTodasAsync(bool soloActivas = true, int? idProvincia = null);
    Task<BaseResponse<ZonaResponseDto>> ObtenerPorIdAsync(int idZona);
    Task<BaseResponse<ZonaResponseDto>> CrearAsync(CrearZonaDto dto);
    Task<BaseResponse<ZonaResponseDto>> ActualizarAsync(int idZona, ActualizarZonaDto dto);
    Task<BaseResponse<bool>> EliminarAsync(int idZona); // Borrado lógico
}