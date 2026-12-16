using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using OficiosApp.Shared.Dtos.Base;
using OficiosApp.Shared.Dtos.Favoritos;
using OficiosApp.Shared.Dtos.HorariosAtencion;
using OficiosApp.Shared.Dtos.Notificaciones;
using OficiosApp.Shared.Dtos.Portfolio;
using OficiosApp.Shared.Dtos.Profesionales;
using OficiosApp.Shared.Dtos.Reportes;
using OficiosApp.Shared.Dtos.Zonas;

namespace OficiosApp.Mobile.Services;

public class ProfesionalMobileService : IProfesionalMobileService
{
    public const string TagFotoPerfil = "[PERFIL]";

    // Cache en memoria de previsualización inmediata para archivos recién subidos en la sesión
    private static readonly ConcurrentDictionary<string, string> PreviewsSesion = new(StringComparer.OrdinalIgnoreCase);

    private readonly HttpClient _httpClient;

    public ProfesionalMobileService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<ProfesionalResponseDto>> ObtenerTodosAsync()
    {
        try
        {
            var respuesta = await _httpClient.GetFromJsonAsync<BaseResponse<List<ProfesionalResponseDto>>>("api/profesionales");
            if (respuesta != null && respuesta.Success && respuesta.Data != null)
            {
                foreach (var p in respuesta.Data)
                {
                    p.FotoPerfilUrl = NormalizarUrlImagen(p.FotoPerfilUrl);
                }
                return respuesta.Data;
            }
            return new List<ProfesionalResponseDto>();
        }
        catch
        {
            return new List<ProfesionalResponseDto>();
        }
    }

    public async Task<ProfesionalResponseDto?> ObtenerPerfilAsync(int idUsuario)
    {
        try
        {
            var respuesta = await _httpClient.GetFromJsonAsync<BaseResponse<ProfesionalResponseDto>>($"api/profesionales/{idUsuario}");
            if (respuesta != null && respuesta.Success && respuesta.Data != null)
            {
                if (string.IsNullOrWhiteSpace(respuesta.Data.FotoPerfilUrl))
                {
                    respuesta.Data.FotoPerfilUrl = await ObtenerFotoPerfilAsync(idUsuario);
                }
                else
                {
                    respuesta.Data.FotoPerfilUrl = NormalizarUrlImagen(respuesta.Data.FotoPerfilUrl);
                }
                return respuesta.Data;
            }
            return null;
        }
        catch
        {
            return null;
        }
    }

    public async Task<ProfesionalResponseDto?> ActualizarPerfilAsync(ActualizarProfesionalDto dto)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync("api/profesionales/mi-perfil-profesional", dto);
            if (!response.IsSuccessStatusCode)
                return null;

            var resultado = await response.Content.ReadFromJsonAsync<BaseResponse<ProfesionalResponseDto>>();
            return resultado != null && resultado.Success ? resultado.Data : null;
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> AsignarCategoriasAsync(List<int> idsCategorias)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync("api/profesionales/mis-categorias", idsCategorias);
            if (!response.IsSuccessStatusCode)
                return false;

            var resultado = await response.Content.ReadFromJsonAsync<BaseResponse<bool>>();
            return resultado != null && resultado.Success;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> AsignarZonasAsync(List<int> idsZonas)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync("api/profesionales/mis-zonas", idsZonas);
            if (!response.IsSuccessStatusCode)
                return false;

            var resultado = await response.Content.ReadFromJsonAsync<BaseResponse<bool>>();
            return resultado != null && resultado.Success;
        }
        catch
        {
            return false;
        }
    }

    public async Task<List<ProvinciaResponseDto>> ObtenerProvinciasAsync()
    {
        try
        {
            var respuesta = await _httpClient.GetFromJsonAsync<BaseResponse<List<ProvinciaResponseDto>>>("api/zonas/provincias");
            if (respuesta != null && respuesta.Success && respuesta.Data != null && respuesta.Data.Count > 0)
            {
                return respuesta.Data;
            }
        }
        catch
        {
            // Fallback local si el servidor remoto aún no expone api/zonas/provincias
        }

        return CatalogoArgentina.ObtenerProvinciasFallback();
    }

    public async Task<List<ZonaResponseDto>> ObtenerZonasAsync()
    {
        try
        {
            var respuesta = await _httpClient.GetFromJsonAsync<BaseResponse<List<ZonaResponseDto>>>("api/zonas?soloActivas=true");
            if (respuesta != null && respuesta.Success && respuesta.Data != null)
            {
                var lista = respuesta.Data;
                if (lista.Any(z => string.IsNullOrWhiteSpace(z.Provincia)))
                {
                    var provincias = await ObtenerProvinciasAsync();
                    CatalogoArgentina.EnriquecerZonasSinProvincia(lista, provincias);
                }
                return lista;
            }
            return new List<ZonaResponseDto>();
        }
        catch
        {
            return new List<ZonaResponseDto>();
        }
    }

    public async Task<List<HorarioAtencionResponseDto>> ObtenerHorariosAsync(int idProfesional)
    {
        try
        {
            var respuesta = await _httpClient.GetFromJsonAsync<BaseResponse<List<HorarioAtencionResponseDto>>>($"api/horariosatencion/profesional/{idProfesional}");
            if (respuesta != null && respuesta.Success && respuesta.Data != null)
            {
                return respuesta.Data.OrderBy(h => h.DiaSemana).ToList();
            }
            return new List<HorarioAtencionResponseDto>();
        }
        catch
        {
            return new List<HorarioAtencionResponseDto>();
        }
    }

    public async Task<bool> SincronizarHorariosAsync(List<CrearOActualizarHorarioDto> horarios)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync("api/horariosatencion/sincronizar-semana", horarios);
            if (!response.IsSuccessStatusCode)
                return false;

            var resultado = await response.Content.ReadFromJsonAsync<BaseResponse<bool>>();
            return resultado != null && resultado.Success;
        }
        catch
        {
            return false;
        }
    }

    public async Task<string?> ObtenerFotoPerfilAsync(int idProfesional)
    {
        var todas = await ObtenerTodasFotosRawAsync(idProfesional);
        var url = todas
            .Where(f => string.Equals(f.Descripcion?.Trim(), TagFotoPerfil, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => f.FechaCarga)
            .Select(f => f.ImagenUrl)
            .FirstOrDefault();

        return NormalizarUrlImagen(url);
    }

    public async Task<List<FotoPortfolioResponseDto>> ObtenerFotosTrabajosAsync(int idProfesional)
    {
        var todas = await ObtenerTodasFotosRawAsync(idProfesional);
        var lista = todas
            .Where(f => !string.Equals(f.Descripcion?.Trim(), TagFotoPerfil, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => f.FechaCarga)
            .ToList();

        foreach (var f in lista)
        {
            f.ImagenUrl = NormalizarUrlImagen(f.ImagenUrl) ?? f.ImagenUrl;
        }

        return lista;
    }

    public async Task<(bool Exito, string? Url, string Mensaje)> SubirArchivoImagenAsync(Stream archivoStream, string nombreArchivo, string contentType)
    {
        try
        {
            var mime = string.IsNullOrWhiteSpace(contentType) ? "image/jpeg" : contentType;

            // Copiar primero a MemoryStream evita fallos de BrowserFileStream con HttpClient
            using var ms = new MemoryStream();
            await archivoStream.CopyToAsync(ms);
            var bytes = ms.ToArray();
            if (bytes.Length == 0)
            {
                return (false, null, "El archivo seleccionado está vacío.");
            }

            ms.Position = 0;

            using var form = new MultipartFormDataContent();
            using var ByteContent = new ByteArrayContent(bytes);
            ByteContent.Headers.ContentType = new MediaTypeHeaderValue(mime);
            form.Add(ByteContent, "archivo", nombreArchivo);

            var response = await _httpClient.PostAsync("api/fotosportfolio/subir-archivo", form);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return (false, null, "Para subir archivos locales republicá OficiosApp.API en MonsterASP, o pegá una URL directa de imagen.");
            }

            var resultado = await response.Content.ReadFromJsonAsync<BaseResponse<string>>();
            if (response.IsSuccessStatusCode && resultado?.Success == true && !string.IsNullOrWhiteSpace(resultado.Data))
            {
                var urlRemota = NormalizarUrlRemotaParaGuardar(resultado.Data);
                var dataUrlPreview = $"data:{mime};base64,{Convert.ToBase64String(bytes)}";
                PreviewsSesion[urlRemota] = dataUrlPreview;
                PreviewsSesion[resultado.Data] = dataUrlPreview;

                return (true, urlRemota, "Imagen subida correctamente.");
            }

            return (false, null, resultado?.ErrorMessage ?? "No se pudo subir el archivo de imagen.");
        }
        catch (Exception ex)
        {
            return (false, null, "Error al subir imagen: " + ex.Message);
        }
    }

    public async Task<(bool Exito, string Mensaje)> GuardarFotoPerfilAsync(int idProfesional, string imagenUrl)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(imagenUrl))
                return (false, "Ingresá o seleccioná una imagen válida.");

            // Limpiar fotos de perfil anteriores (compatible incluso con versión previa del servidor)
            var todas = await ObtenerTodasFotosRawAsync(idProfesional);
            foreach (var previa in todas.Where(f => string.Equals(f.Descripcion?.Trim(), TagFotoPerfil, StringComparison.OrdinalIgnoreCase)))
            {
                await EliminarFotoPortfolioAsync(previa.IdFoto);
            }

            var dto = new CrearFotoPortfolioDto
            {
                ImagenUrl = imagenUrl.Trim(),
                Descripcion = TagFotoPerfil
            };

            var response = await _httpClient.PostAsJsonAsync("api/fotosportfolio", dto);
            if (response.IsSuccessStatusCode)
                return (true, "¡Foto de perfil actualizada!");

            var err = await response.Content.ReadFromJsonAsync<BaseResponse<FotoPortfolioResponseDto>>();
            return (false, err?.ErrorMessage ?? "No se pudo guardar la foto de perfil.");
        }
        catch (Exception ex)
        {
            return (false, "Error de conexión: " + ex.Message);
        }
    }

    public async Task<(bool Exito, string Mensaje)> AgregarFotoTrabajoAsync(string imagenUrl, string? descripcion)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(imagenUrl))
                return (false, "Seleccioná una imagen o ingresá una URL.");

            var dto = new CrearFotoPortfolioDto
            {
                ImagenUrl = imagenUrl.Trim(),
                Descripcion = string.IsNullOrWhiteSpace(descripcion) ? "Trabajo realizado" : descripcion.Trim()
            };

            var response = await _httpClient.PostAsJsonAsync("api/fotosportfolio", dto);
            if (response.IsSuccessStatusCode)
                return (true, "¡Foto agregada a tu portfolio de trabajos!");

            var err = await response.Content.ReadFromJsonAsync<BaseResponse<FotoPortfolioResponseDto>>();
            return (false, err?.ErrorMessage ?? "No se pudo guardar la foto en el portfolio.");
        }
        catch (Exception ex)
        {
            return (false, "Error de conexión: " + ex.Message);
        }
    }

    public async Task<bool> EliminarFotoPortfolioAsync(int idFoto)
    {
        try
        {
            var response = await _httpClient.DeleteAsync($"api/fotosportfolio/{idFoto}");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    private async Task<List<FotoPortfolioResponseDto>> ObtenerTodasFotosRawAsync(int idProfesional)
    {
        try
        {
            var resp = await _httpClient.GetFromJsonAsync<BaseResponse<List<FotoPortfolioResponseDto>>>($"api/fotosportfolio/profesional/{idProfesional}");
            return resp?.Success == true && resp.Data != null ? resp.Data : new List<FotoPortfolioResponseDto>();
        }
        catch
        {
            return new List<FotoPortfolioResponseDto>();
        }
    }

    private string NormalizarUrlRemotaParaGuardar(string url)
    {
        var limpia = url.Trim();

        if (limpia.StartsWith("http://oficiosapi.runasp.net", StringComparison.OrdinalIgnoreCase))
        {
            limpia = "https://" + limpia["http://".Length..];
        }

        // Convertir rutas antiguas /uploads/{archivo} al endpoint directo del controlador
        const string segmentoUploads = "/uploads/";
        var idx = limpia.IndexOf(segmentoUploads, StringComparison.OrdinalIgnoreCase);
        if (idx >= 0 && limpia.Contains("oficiosapi.runasp.net", StringComparison.OrdinalIgnoreCase))
        {
            var nombreArchivo = limpia[(idx + segmentoUploads.Length)..];
            if (!string.IsNullOrWhiteSpace(nombreArchivo) && !nombreArchivo.Contains('/'))
            {
                var baseUri = _httpClient.BaseAddress?.ToString().TrimEnd('/') ?? "https://oficiosapi.runasp.net";
                limpia = $"{baseUri}/api/fotosportfolio/archivo/{nombreArchivo}";
            }
        }

        return limpia;
    }

    private string? NormalizarUrlImagen(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        var limpia = url.Trim();
        if (PreviewsSesion.TryGetValue(limpia, out var previewDataUrl))
            return previewDataUrl;

        var normalizada = NormalizarUrlRemotaParaGuardar(limpia);
        if (PreviewsSesion.TryGetValue(normalizada, out var previewNormalizada))
            return previewNormalizada;

        return normalizada;
    }

    // ==================== FAVORITOS ====================

    public async Task<List<FavoritoResponseDto>> ObtenerMisFavoritosAsync()
    {
        try
        {
            var resp = await _httpClient.GetFromJsonAsync<BaseResponse<List<FavoritoResponseDto>>>("api/favoritos/mis-favoritos");
            return resp?.Success == true && resp.Data != null ? resp.Data : new List<FavoritoResponseDto>();
        }
        catch
        {
            return new List<FavoritoResponseDto>();
        }
    }

    public async Task<bool> EsFavoritoAsync(int idProfesional)
    {
        try
        {
            var resp = await _httpClient.GetFromJsonAsync<BaseResponse<bool>>($"api/favoritos/comprobar/{idProfesional}");
            return resp?.Success == true && resp.Data;
        }
        catch
        {
            return false;
        }
    }

    public async Task<(bool Exito, string Mensaje)> AgregarFavoritoAsync(int idProfesional)
    {
        try
        {
            var resp = await _httpClient.PostAsJsonAsync("api/favoritos", new AgregarFavoritoDto
            {
                IdUsuarioProfesional = idProfesional
            });
            if (resp.IsSuccessStatusCode)
                return (true, "Agregado a tus favoritos.");

            try
            {
                var err = await resp.Content.ReadFromJsonAsync<BaseResponse<bool>>();
                if (!string.IsNullOrWhiteSpace(err?.ErrorMessage))
                    return (false, err.ErrorMessage);
            }
            catch { }

            return (false, $"No se pudo guardar (HTTP {(int)resp.StatusCode}).");
        }
        catch (Exception ex)
        {
            return (false, "Error de conexión: " + ex.Message);
        }
    }

    public async Task<(bool Exito, string Mensaje)> EliminarFavoritoAsync(int idProfesional)
    {
        try
        {
            var resp = await _httpClient.DeleteAsync($"api/favoritos/{idProfesional}");
            if (resp.IsSuccessStatusCode)
                return (true, "Quitado de tus favoritos.");

            return (false, $"No se pudo quitar (HTTP {(int)resp.StatusCode}).");
        }
        catch (Exception ex)
        {
            return (false, "Error de conexión: " + ex.Message);
        }
    }

    // ==================== NOTIFICACIONES ====================

    public async Task<List<NotificacionResponseDto>> ObtenerMisNotificacionesAsync(bool soloNoLeidas = false)
    {
        try
        {
            var url = soloNoLeidas ? "api/notificaciones?soloNoLeidas=true" : "api/notificaciones";
            var resp = await _httpClient.GetFromJsonAsync<BaseResponse<List<NotificacionResponseDto>>>(url);
            return resp?.Success == true && resp.Data != null ? resp.Data : new List<NotificacionResponseDto>();
        }
        catch
        {
            return new List<NotificacionResponseDto>();
        }
    }

    public async Task<int> ContarNotificacionesNoLeidasAsync()
    {
        try
        {
            var resp = await _httpClient.GetFromJsonAsync<BaseResponse<int>>("api/notificaciones/contador-no-leidas");
            return resp?.Success == true ? resp.Data : 0;
        }
        catch
        {
            return 0;
        }
    }

    public async Task<bool> MarcarNotificacionLeidaAsync(int idNotificacion)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Patch, $"api/notificaciones/{idNotificacion}/leer");
            var resp = await _httpClient.SendAsync(req);
            return resp.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> MarcarTodasNotificacionesLeidasAsync()
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Patch, "api/notificaciones/leer-todas");
            var resp = await _httpClient.SendAsync(req);
            return resp.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> EliminarNotificacionAsync(int idNotificacion)
    {
        try
        {
            var resp = await _httpClient.DeleteAsync($"api/notificaciones/{idNotificacion}");
            return resp.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    // ==================== REPORTES DE USUARIOS ====================

    public async Task<(bool Exito, string Mensaje)> CrearReporteAsync(CrearReporteDto dto)
    {
        try
        {
            var resp = await _httpClient.PostAsJsonAsync("api/reportesusuarios", dto);
            if (resp.IsSuccessStatusCode)
                return (true, "Tu reporte fue enviado al equipo administrador para revisión.");

            try
            {
                var err = await resp.Content.ReadFromJsonAsync<BaseResponse<ReporteUsuarioResponseDto>>();
                if (!string.IsNullOrWhiteSpace(err?.ErrorMessage))
                    return (false, err.ErrorMessage);
            }
            catch { }

            return (false, $"No se pudo enviar el reporte (HTTP {(int)resp.StatusCode}).");
        }
        catch (Exception ex)
        {
            return (false, "Error de conexión: " + ex.Message);
        }
    }
}
