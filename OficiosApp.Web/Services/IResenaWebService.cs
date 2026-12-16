using OficiosApp.Shared.Dtos.Reportes;
using OficiosApp.Shared.Dtos.Resenas;

namespace OficiosApp.Web.Services;

public interface IResenaWebService
{
    Task<List<ResenaResponseDto>> ObtenerTodasAsync();
    Task<List<ResenaResponseDto>> ObtenerPorProfesionalAsync(int idUsuarioProfesional);
    Task<bool> EliminarAsync(int idResena);

    // Reportes de usuarios
    Task<List<ReporteUsuarioResponseDto>> ObtenerReportesAsync(string? estado = null);
    Task<bool> ResolverReporteAsync(int idReporte, string estado);
}

