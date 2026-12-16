using OficiosApp.Shared.Dtos.Favoritos;
using OficiosApp.Shared.Dtos.HorariosAtencion;
using OficiosApp.Shared.Dtos.Notificaciones;
using OficiosApp.Shared.Dtos.Portfolio;
using OficiosApp.Shared.Dtos.Profesionales;
using OficiosApp.Shared.Dtos.Reportes;
using OficiosApp.Shared.Dtos.Zonas;

namespace OficiosApp.Mobile.Services;

public interface IProfesionalMobileService
{
    Task<List<ProfesionalResponseDto>> ObtenerTodosAsync();
    Task<ProfesionalResponseDto?> ObtenerPerfilAsync(int idUsuario);
    Task<ProfesionalResponseDto?> ActualizarPerfilAsync(ActualizarProfesionalDto dto);
    Task<bool> AsignarCategoriasAsync(List<int> idsCategorias);
    Task<bool> AsignarZonasAsync(List<int> idsZonas);
    Task<List<ProvinciaResponseDto>> ObtenerProvinciasAsync();
    Task<List<ZonaResponseDto>> ObtenerZonasAsync();
    Task<List<HorarioAtencionResponseDto>> ObtenerHorariosAsync(int idProfesional);
    Task<bool> SincronizarHorariosAsync(List<CrearOActualizarHorarioDto> horarios);

    // Fotos de perfil y trabajos realizados (Portfolio)
    Task<string?> ObtenerFotoPerfilAsync(int idProfesional);
    Task<List<FotoPortfolioResponseDto>> ObtenerFotosTrabajosAsync(int idProfesional);
    Task<(bool Exito, string? Url, string Mensaje)> SubirArchivoImagenAsync(Stream archivoStream, string nombreArchivo, string contentType);
    Task<(bool Exito, string Mensaje)> GuardarFotoPerfilAsync(int idProfesional, string imagenUrl);
    Task<(bool Exito, string Mensaje)> AgregarFotoTrabajoAsync(string imagenUrl, string? descripcion);
    Task<bool> EliminarFotoPortfolioAsync(int idFoto);

    // Favoritos del cliente
    Task<List<FavoritoResponseDto>> ObtenerMisFavoritosAsync();
    Task<bool> EsFavoritoAsync(int idProfesional);
    Task<(bool Exito, string Mensaje)> AgregarFavoritoAsync(int idProfesional);
    Task<(bool Exito, string Mensaje)> EliminarFavoritoAsync(int idProfesional);

    // Notificaciones internas (bandeja de la campanita)
    Task<List<NotificacionResponseDto>> ObtenerMisNotificacionesAsync(bool soloNoLeidas = false);
    Task<int> ContarNotificacionesNoLeidasAsync();
    Task<bool> MarcarNotificacionLeidaAsync(int idNotificacion);
    Task<bool> MarcarTodasNotificacionesLeidasAsync();
    Task<bool> EliminarNotificacionAsync(int idNotificacion);

    // Reportes de usuarios
    Task<(bool Exito, string Mensaje)> CrearReporteAsync(CrearReporteDto dto);
}
