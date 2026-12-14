using OficiosApp.Shared.Dtos.Citas;
using OficiosApp.Shared.Dtos.Citas.Response;
using OficiosApp.Shared.Dtos.Resenas;

namespace OficiosApp.Mobile.Services;

public interface ICitaMobileService
{
    Task<List<CitaResponseDto>> ObtenerMisCitasProfesionalAsync();
    Task<List<CitaResponseDto>> ObtenerMisCitasClienteAsync();
    Task<(bool Exito, string Mensaje)> CrearCitaAsync(CrearCitaDto dto);
    Task<bool> CambiarEstadoCitaAsync(int idCita, int nuevoEstadoId, string? observaciones = null);
    Task<List<HistorialEstadoCitaResponseDto>> ObtenerHistorialCitaAsync(int idCita);
    Task<ResenaResponseDto?> ObtenerResenaPorCitaAsync(int idCita);
    Task<List<ResenaResponseDto>> ObtenerResenasProfesionalAsync(int idProfesional);
    Task<(bool Exito, string Mensaje)> CrearResenaAsync(CrearResenaDto dto);
}
