using OficiosApp.Shared.Dtos.Resenas;

namespace OficiosApp.Web.Services;

public interface IResenaWebService
{
    Task<List<ResenaResponseDto>> ObtenerTodasAsync();
    Task<List<ResenaResponseDto>> ObtenerPorProfesionalAsync(int idUsuarioProfesional);
    Task<bool> EliminarAsync(int idResena);
}

