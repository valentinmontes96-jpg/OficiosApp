using System.Net.Http.Json;
using OficiosApp.Shared.Dtos.Base;
using OficiosApp.Shared.Dtos.Citas;
using OficiosApp.Shared.Dtos.Citas.Response;
using OficiosApp.Shared.Dtos.Resenas;
using OficiosApp.Shared.Dtos.Usuarios;

namespace OficiosApp.Mobile.Services;

public class CitaMobileService : ICitaMobileService
{
    private readonly HttpClient _httpClient;

    public CitaMobileService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<CitaResponseDto>> ObtenerMisCitasProfesionalAsync()
    {
        try
        {
            var respuesta = await _httpClient.GetFromJsonAsync<BaseResponse<List<CitaResponseDto>>>("api/citas/mis-citas-profesional");
            if (respuesta != null && respuesta.Success && respuesta.Data != null)
            {
                await EnriquecerDatosUsuariosEnCitasAsync(respuesta.Data);
                return respuesta.Data
                    .OrderByDescending(c => c.FechaServicioPactada)
                    .ToList();
            }

            return new List<CitaResponseDto>();
        }
        catch
        {
            return new List<CitaResponseDto>();
        }
    }

    public async Task<List<CitaResponseDto>> ObtenerMisCitasClienteAsync()
    {
        try
        {
            var respuesta = await _httpClient.GetFromJsonAsync<BaseResponse<List<CitaResponseDto>>>("api/citas/mis-citas-cliente");
            if (respuesta != null && respuesta.Success && respuesta.Data != null)
            {
                await EnriquecerDatosUsuariosEnCitasAsync(respuesta.Data);
                return respuesta.Data
                    .OrderByDescending(c => c.FechaServicioPactada)
                    .ToList();
            }

            return new List<CitaResponseDto>();
        }
        catch
        {
            return new List<CitaResponseDto>();
        }
    }

    public async Task<(bool Exito, string Mensaje)> CrearCitaAsync(CrearCitaDto dto)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/citas", dto);
            if (response.IsSuccessStatusCode)
            {
                return (true, "Solicitud de cita enviada con éxito.");
            }

            var resultado = await response.Content.ReadFromJsonAsync<BaseResponse<CitaResponseDto>>();
            return (false, resultado?.ErrorMessage ?? "No se pudo registrar la cita.");
        }
        catch (Exception ex)
        {
            return (false, "Error de conexión: " + ex.Message);
        }
    }

    public async Task<bool> CambiarEstadoCitaAsync(int idCita, int nuevoEstadoId, string? observaciones = null)
    {
        try
        {
            var dto = new CambiarEstadoCitaDto
            {
                NuevoEstadoId = nuevoEstadoId,
                Observaciones = observaciones
            };

            var response = await _httpClient.PatchAsJsonAsync($"api/citas/{idCita}/estado", dto);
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

    public async Task<List<HistorialEstadoCitaResponseDto>> ObtenerHistorialCitaAsync(int idCita)
    {
        try
        {
            var respuesta = await _httpClient.GetFromJsonAsync<BaseResponse<List<HistorialEstadoCitaResponseDto>>>($"api/citas/{idCita}/historial");
            if (respuesta != null && respuesta.Success && respuesta.Data != null)
            {
                return respuesta.Data;
            }
            return new List<HistorialEstadoCitaResponseDto>();
        }
        catch
        {
            return new List<HistorialEstadoCitaResponseDto>();
        }
    }

    public async Task<ResenaResponseDto?> ObtenerResenaPorCitaAsync(int idCita)
    {
        try
        {
            var response = await _httpClient.GetAsync($"api/resenas/cita/{idCita}");
            if (!response.IsSuccessStatusCode)
                return null;

            var resultado = await response.Content.ReadFromJsonAsync<BaseResponse<ResenaResponseDto>>();
            return resultado != null && resultado.Success ? resultado.Data : null;
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<ResenaResponseDto>> ObtenerResenasProfesionalAsync(int idProfesional)
    {
        try
        {
            var respuesta = await _httpClient.GetFromJsonAsync<BaseResponse<List<ResenaResponseDto>>>($"api/resenas/profesional/{idProfesional}");
            if (respuesta != null && respuesta.Success && respuesta.Data != null && respuesta.Data.Count > 0)
            {
                return respuesta.Data.OrderByDescending(r => r.FechaCreacion).ToList();
            }

            // Fallback si el servidor aún no cruza Citas en /profesional/{id}
            var todasResenas = await _httpClient.GetFromJsonAsync<BaseResponse<List<ResenaResponseDto>>>("api/resenas");
            var todasCitas = await _httpClient.GetFromJsonAsync<BaseResponse<List<CitaResponseDto>>>("api/citas");
            if (todasResenas?.Data != null && todasCitas?.Data != null)
            {
                var citasPro = todasCitas.Data
                    .Where(c => c.IdUsuarioProfesional == idProfesional)
                    .ToDictionary(c => c.IdCita);

                var lista = todasResenas.Data
                    .Where(r => citasPro.ContainsKey(r.IdCita))
                    .OrderByDescending(r => r.FechaCreacion)
                    .ToList();

                if (lista.Any(r => string.IsNullOrWhiteSpace(r.NombreCliente)))
                {
                    var usuarios = await ObtenerMapaUsuariosAsync();
                    foreach (var r in lista)
                    {
                        if (citasPro.TryGetValue(r.IdCita, out var cita) && usuarios.TryGetValue(cita.IdUsuarioCliente, out var cli))
                        {
                            r.IdUsuarioCliente = cli.IdUsuario;
                            r.NombreCliente = $"{cli.Nombre} {cli.Apellido}".Trim();
                            r.EmailCliente = cli.Email;
                        }
                    }
                }

                return lista;
            }

            return new List<ResenaResponseDto>();
        }
        catch
        {
            return new List<ResenaResponseDto>();
        }
    }

    public async Task<(bool Exito, string Mensaje)> CrearResenaAsync(CrearResenaDto dto)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/resenas", dto);
            if (response.IsSuccessStatusCode)
            {
                return (true, "¡Gracias! Tu calificación fue registrada con éxito.");
            }

            var resultado = await response.Content.ReadFromJsonAsync<BaseResponse<ResenaResponseDto>>();
            return (false, resultado?.ErrorMessage ?? "No se pudo registrar la calificación.");
        }
        catch (Exception ex)
        {
            return (false, "Error de conexión: " + ex.Message);
        }
    }

    private async Task EnriquecerDatosUsuariosEnCitasAsync(List<CitaResponseDto> citas)
    {
        if (citas.Count == 0)
            return;

        bool faltanDatos = citas.Any(c =>
            string.IsNullOrWhiteSpace(c.NombreCliente) ||
            string.IsNullOrWhiteSpace(c.NombreProfesional));

        if (!faltanDatos)
            return;

        var usuariosPorId = await ObtenerMapaUsuariosAsync();
        if (usuariosPorId.Count == 0)
            return;

        foreach (var c in citas)
        {
            if (string.IsNullOrWhiteSpace(c.NombreCliente) && usuariosPorId.TryGetValue(c.IdUsuarioCliente, out var cli))
            {
                c.NombreCliente = $"{cli.Nombre} {cli.Apellido}".Trim();
                c.EmailCliente = cli.Email;
                c.TelefonoCliente = cli.Telefono;
            }

            if (string.IsNullOrWhiteSpace(c.NombreProfesional) && usuariosPorId.TryGetValue(c.IdUsuarioProfesional, out var pro))
            {
                c.NombreProfesional = $"{pro.Nombre} {pro.Apellido}".Trim();
                c.EmailProfesional = pro.Email;
                c.TelefonoProfesional = pro.Telefono;
            }
        }
    }

    private async Task<Dictionary<int, UsuarioDto>> ObtenerMapaUsuariosAsync()
    {
        try
        {
            var resp = await _httpClient.GetFromJsonAsync<BaseResponse<List<UsuarioDto>>>("api/usuarios");
            if (resp?.Success == true && resp.Data != null)
            {
                return resp.Data.ToDictionary(u => u.IdUsuario);
            }
        }
        catch
        {
            // Ignorar si no hay red
        }

        return new Dictionary<int, UsuarioDto>();
    }
}
