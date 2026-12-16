using Microsoft.Extensions.Logging;
using OficiosApp.Application.Interfaces;
using OficiosApp.Domain.Entities;
using OficiosApp.Domain.Interfaces;
using OficiosApp.Shared.Dtos.Base;
using OficiosApp.Shared.Dtos.Citas;
using OficiosApp.Shared.Dtos.Citas.Response;

namespace OficiosApp.Application.Services;

public class CitaService : ICitaService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CitaService> _logger;

    public CitaService(IUnitOfWork unitOfWork, ILogger<CitaService> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<BaseResponse<IEnumerable<CitaResponseDto>>> ObtenerTodasAsync()
    {
        var citas = await _unitOfWork.Citas.ObtenerTodosAsync();
        var lista = await MapearListaADtoAsync(citas);
        return new BaseResponse<IEnumerable<CitaResponseDto>>
        {
            Success = true,
            Data = lista
        };
    }

    public async Task<BaseResponse<CitaResponseDto>> ObtenerPorIdAsync(int idCita)
    {
        var cita = await _unitOfWork.Citas.ObtenerPorIdAsync(idCita);
        if (cita == null)
            return new BaseResponse<CitaResponseDto> { Success = false, ErrorMessage = "Cita no encontrada." };

        var dto = (await MapearListaADtoAsync(new[] { cita })).First();
        return new BaseResponse<CitaResponseDto> { Success = true, Data = dto };
    }

    public async Task<BaseResponse<IEnumerable<CitaResponseDto>>> ObtenerPorClienteAsync(int idUsuarioCliente)
    {
        var citas = await _unitOfWork.Citas.ObtenerTodosAsync();
        var filtradas = citas.Where(c => c.IdUsuarioCliente == idUsuarioCliente).ToList();
        var lista = await MapearListaADtoAsync(filtradas);

        return new BaseResponse<IEnumerable<CitaResponseDto>> { Success = true, Data = lista };
    }

    public async Task<BaseResponse<IEnumerable<CitaResponseDto>>> ObtenerPorProfesionalAsync(int idUsuarioProfesional)
    {
        var citas = await _unitOfWork.Citas.ObtenerTodosAsync();
        var filtradas = citas.Where(c => c.IdUsuarioProfesional == idUsuarioProfesional).ToList();
        var lista = await MapearListaADtoAsync(filtradas);

        return new BaseResponse<IEnumerable<CitaResponseDto>> { Success = true, Data = lista };
    }

    public async Task<BaseResponse<CitaResponseDto>> CrearAsync(int idUsuarioCliente, CrearCitaDto dto, int idEstadoInicial = 1)
    {
        if (idUsuarioCliente == dto.IdUsuarioProfesional)
        {
            return new BaseResponse<CitaResponseDto>
            {
                Success = false,
                ErrorMessage = "No podés agendar una cita con vos mismo."
            };
        }

        var errorHorario = await ValidarDisponibilidadHorarioAsync(dto.IdUsuarioProfesional, dto.FechaServicioPactada);
        if (errorHorario != null)
        {
            return new BaseResponse<CitaResponseDto>
            {
                Success = false,
                ErrorMessage = errorHorario
            };
        }

        if (await _unitOfWork.Clientes.ObtenerPorIdAsync(idUsuarioCliente) == null)
        {
            await _unitOfWork.Clientes.AgregarAsync(new Cliente { IdUsuario = idUsuarioCliente });
            await _unitOfWork.GuardarCambiosAsync();
        }

        if (await _unitOfWork.Profesionales.ObtenerPorIdAsync(dto.IdUsuarioProfesional) == null)
        {
            await _unitOfWork.Profesionales.AgregarAsync(new Profesional
            {
                IdUsuario = dto.IdUsuarioProfesional,
                UltimaActualizacionDisponibilidad = DateTime.UtcNow
            });
            await _unitOfWork.GuardarCambiosAsync();
        }

        var nuevaCita = new Cita
        {
            IdUsuarioCliente = idUsuarioCliente,
            IdUsuarioProfesional = dto.IdUsuarioProfesional,
            IdEstadoCita = idEstadoInicial,
            FechaSolicitud = DateTime.UtcNow,
            FechaServicioPactada = dto.FechaServicioPactada,
            DescripcionProblema = dto.DescripcionProblema,
            DireccionServicio = dto.DireccionServicio
        };

        await _unitOfWork.Citas.AgregarAsync(nuevaCita);
        await _unitOfWork.GuardarCambiosAsync();

        var historialInicial = new HistorialEstadoCita
        {
            IdCita = nuevaCita.IdCita,
            IdEstadoCita = idEstadoInicial,
            IdUsuarioAccion = idUsuarioCliente,
            FechaCambio = DateTime.UtcNow,
            Observaciones = "Solicitud creada por el cliente."
        };

        await _unitOfWork.HistorialEstadosCita.AgregarAsync(historialInicial);

        var clienteUsuario = await _unitOfWork.Usuarios.ObtenerPorIdAsync(idUsuarioCliente);
        var nombreCli = clienteUsuario != null
            ? $"{clienteUsuario.Nombre} {clienteUsuario.Apellido}".Trim()
            : "Un cliente";
        var mensajeNotif = $"{nombreCli} solicitó un turno para el {nuevaCita.FechaServicioPactada:dd/MM HH:mm} ({nuevaCita.DireccionServicio}).";
        if (mensajeNotif.Length > 250) mensajeNotif = mensajeNotif[..247] + "...";

        await _unitOfWork.Notificaciones.AgregarAsync(new Notificacion
        {
            IdUsuarioDestinatario = nuevaCita.IdUsuarioProfesional,
            Titulo = "Nueva solicitud de cita",
            Mensaje = mensajeNotif,
            Tipo = "Cita",
            ReferenciaId = nuevaCita.IdCita,
            Leida = false,
            FechaCreacion = DateTime.UtcNow
        });

        await _unitOfWork.GuardarCambiosAsync();

        _logger.LogInformation("Cita {IdCita} creada. Historial inicial registrado con usuario {IdUsuario}", nuevaCita.IdCita, idUsuarioCliente);

        var respuestaDto = (await MapearListaADtoAsync(new[] { nuevaCita })).First();
        return new BaseResponse<CitaResponseDto> { Success = true, Data = respuestaDto };
    }

    public async Task<BaseResponse<CitaResponseDto>> ActualizarAsync(int idCita, ActualizarCitaDto dto)
    {
        var cita = await _unitOfWork.Citas.ObtenerPorIdAsync(idCita);
        if (cita == null)
        {
            _logger.LogWarning("Intento de actualización sobre cita inexistente. ID: {IdCita}", idCita);
            return new BaseResponse<CitaResponseDto> { Success = false, ErrorMessage = "Cita no encontrada." };
        }

        var errorHorario = await ValidarDisponibilidadHorarioAsync(cita.IdUsuarioProfesional, dto.FechaServicioPactada, idCita);
        if (errorHorario != null)
        {
            return new BaseResponse<CitaResponseDto> { Success = false, ErrorMessage = errorHorario };
        }

        cita.FechaServicioPactada = dto.FechaServicioPactada;
        cita.DescripcionProblema = dto.DescripcionProblema;
        cita.DireccionServicio = dto.DireccionServicio;

        if (dto.FechaRespuesta.HasValue)
            cita.FechaRespuesta = dto.FechaRespuesta.Value;

        _unitOfWork.Citas.Actualizar(cita);
        await _unitOfWork.GuardarCambiosAsync();

        _logger.LogInformation("Cita con ID {IdCita} actualizada correctamente", idCita);

        var respuestaDto = (await MapearListaADtoAsync(new[] { cita })).First();
        return new BaseResponse<CitaResponseDto> { Success = true, Data = respuestaDto };
    }

    public async Task<BaseResponse<bool>> CambiarEstadoAsync(int idCita, int idUsuarioAccion, int nuevoIdEstado, string? observaciones = null)
    {
        var cita = await _unitOfWork.Citas.ObtenerPorIdAsync(idCita);
        if (cita == null)
        {
            _logger.LogWarning("Intento de cambio de estado sobre cita inexistente. ID: {IdCita}", idCita);
            return new BaseResponse<bool> { Success = false, ErrorMessage = "Cita no encontrada." };
        }

        if (cita.IdEstadoCita == nuevoIdEstado)
            return new BaseResponse<bool> { Success = false, ErrorMessage = "La cita ya se encuentra en ese estado." };

        var estadoAnterior = cita.IdEstadoCita;
        cita.IdEstadoCita = nuevoIdEstado;
        cita.FechaRespuesta = DateTime.UtcNow;

        _unitOfWork.Citas.Actualizar(cita);

        var entradaHistorial = new HistorialEstadoCita
        {
            IdCita = idCita,
            IdEstadoCita = nuevoIdEstado,
            IdUsuarioAccion = idUsuarioAccion,
            FechaCambio = DateTime.UtcNow,
            Observaciones = observaciones?.Trim()
        };

        await _unitOfWork.HistorialEstadosCita.AgregarAsync(entradaHistorial);

        var accionDelProfesional = idUsuarioAccion == cita.IdUsuarioProfesional;
        var idDestinatario = accionDelProfesional
            ? cita.IdUsuarioCliente
            : cita.IdUsuarioProfesional;

        var actor = await _unitOfWork.Usuarios.ObtenerPorIdAsync(idUsuarioAccion);
        var nombreActor = actor != null
            ? $"{actor.Nombre} {actor.Apellido}".Trim()
            : (accionDelProfesional ? "El profesional" : "El cliente");

        var estadoEntidad = await _unitOfWork.EstadosCita.ObtenerPorIdAsync(nuevoIdEstado);
        var nombreEstado = estadoEntidad?.Nombre ?? ResolverNombreEstadoFallback(nuevoIdEstado);
        var textoObs = string.IsNullOrWhiteSpace(observaciones) ? "" : $" ({observaciones.Trim()})";

        string tituloNotif;
        string mensajeCambio;

        switch (nuevoIdEstado)
        {
            case 2: // Confirmada / Aceptada
                tituloNotif = "¡Tu cita fue aceptada!";
                mensajeCambio = $"{nombreActor} aceptó tu cita para el {cita.FechaServicioPactada:dd/MM HH:mm} en {cita.DireccionServicio}.";
                break;

            case 4: // Completada
                tituloNotif = "¡Trabajo completado!";
                mensajeCambio = $"{nombreActor} marcó como completada tu cita del {cita.FechaServicioPactada:dd/MM HH:mm}. Ya podés calificar el servicio.";
                break;

            case 3: // Cancelada / Rechazada
                if (accionDelProfesional)
                {
                    tituloNotif = "Tu solicitud fue rechazada";
                    mensajeCambio = $"{nombreActor} no pudo aceptar tu cita del {cita.FechaServicioPactada:dd/MM HH:mm}.{textoObs}";
                }
                else
                {
                    tituloNotif = "Cita cancelada por el cliente";
                    mensajeCambio = $"{nombreActor} canceló la cita del {cita.FechaServicioPactada:dd/MM HH:mm}.{textoObs}";
                }
                break;

            default:
                tituloNotif = $"Cita {nombreEstado}";
                mensajeCambio = $"La cita #{cita.IdCita} ({cita.FechaServicioPactada:dd/MM HH:mm}) cambió a estado {nombreEstado}.{textoObs}";
                break;
        }

        if (mensajeCambio.Length > 250) mensajeCambio = mensajeCambio[..247] + "...";

        await _unitOfWork.Notificaciones.AgregarAsync(new Notificacion
        {
            IdUsuarioDestinatario = idDestinatario,
            Titulo = tituloNotif,
            Mensaje = mensajeCambio,
            Tipo = "Cita",
            ReferenciaId = cita.IdCita,
            Leida = false,
            FechaCreacion = DateTime.UtcNow
        });

        await _unitOfWork.GuardarCambiosAsync();

        _logger.LogInformation("Cita {IdCita}: Estado cambiado de {EstadoAnterior} a {NuevoEstado} por usuario {IdUsuario}",
            idCita, estadoAnterior, nuevoIdEstado, idUsuarioAccion);

        return new BaseResponse<bool> { Success = true, Data = true };
    }

    public async Task<BaseResponse<IEnumerable<HistorialEstadoCitaResponseDto>>> ObtenerHistorialAsync(int idCita)
    {
        var historiales = await _unitOfWork.HistorialEstadosCita.ObtenerTodosAsync();
        var usuariosPorId = (await _unitOfWork.Usuarios.ObtenerTodosAsync())
            .ToDictionary(u => u.IdUsuario);
        var estadosPorId = (await _unitOfWork.EstadosCita.ObtenerTodosAsync())
            .ToDictionary(e => e.IdEstadoCita, e => e.Nombre);

        var lista = historiales
            .Where(h => h.IdCita == idCita)
            .OrderByDescending(h => h.FechaCambio)
            .Select(h =>
            {
                usuariosPorId.TryGetValue(h.IdUsuarioAccion, out var usuarioAccion);
                var nombreEstado = estadosPorId.TryGetValue(h.IdEstadoCita, out var estNombre)
                    ? estNombre
                    : ResolverNombreEstadoFallback(h.IdEstadoCita);

                return new HistorialEstadoCitaResponseDto
                {
                    IdHistorial = h.IdHistorial,
                    IdCita = h.IdCita,
                    IdEstadoCita = h.IdEstadoCita,
                    NombreEstado = nombreEstado,
                    IdUsuarioAccion = h.IdUsuarioAccion,
                    NombreUsuarioAccion = usuarioAccion != null
                        ? $"{usuarioAccion.Nombre} {usuarioAccion.Apellido}".Trim()
                        : string.Empty,
                    EmailUsuarioAccion = usuarioAccion?.Email ?? string.Empty,
                    FechaCambio = h.FechaCambio,
                    Observaciones = h.Observaciones
                };
            })
            .ToList();

        return new BaseResponse<IEnumerable<HistorialEstadoCitaResponseDto>>
        {
            Success = true,
            Data = lista
        };
    }

    private async Task<string?> ValidarDisponibilidadHorarioAsync(int idUsuarioProfesional, DateTime fechaPactada, int? idCitaExcluir = null)
    {
        // Tolerancia frente a diferencia horaria del servidor (Argentina UTC-3)
        if (fechaPactada < DateTime.UtcNow.AddHours(-3).AddMinutes(-5))
        {
            return "La fecha y hora elegidas ya pasaron. Seleccioná un horario futuro.";
        }

        var todosHorarios = await _unitOfWork.HorariosAtencion.ObtenerTodosAsync();
        var horariosPro = todosHorarios
            .Where(h => h.IdUsuarioProfesional == idUsuarioProfesional)
            .OrderBy(h => h.DiaSemana)
            .ThenBy(h => h.HoraApertura)
            .ToList();

        if (!horariosPro.Any())
        {
            return "El profesional aún no configuró sus días y horarios de atención.";
        }

        byte diaSolicitado = (byte)fechaPactada.DayOfWeek;
        var franjasDelDia = horariosPro
            .Where(h => h.DiaSemana == diaSolicitado)
            .OrderBy(h => h.HoraApertura)
            .ToList();

        if (!franjasDelDia.Any())
        {
            var diasDisponibles = string.Join(", ", horariosPro
                .Select(h => h.DiaSemana)
                .Distinct()
                .OrderBy(d => d == 0 ? 7 : d)
                .Select(ObtenerNombreDia));

            return $"El profesional no atiende los días {ObtenerNombreDia(diaSolicitado)}. Días de atención: {diasDisponibles}.";
        }

        var horaSolicitada = new TimeSpan(fechaPactada.Hour, fechaPactada.Minute, 0);
        bool dentroDeFranja = franjasDelDia.Any(h => horaSolicitada >= h.HoraApertura && horaSolicitada <= h.HoraCierre);

        if (!dentroDeFranja)
        {
            var textoFranjas = string.Join(" y ", franjasDelDia
                .Select(h => $"{h.HoraApertura:hh\\:mm} a {h.HoraCierre:hh\\:mm} hs"));

            return $"El horario elegido ({horaSolicitada:hh\\:mm} hs) no coincide con la disponibilidad del {ObtenerNombreDia(diaSolicitado)} ({textoFranjas}).";
        }

        var citasExistentes = await _unitOfWork.Citas.ObtenerTodosAsync();
        bool turnoOcupado = citasExistentes.Any(c =>
            c.IdUsuarioProfesional == idUsuarioProfesional &&
            c.IdCita != idCitaExcluir &&
            (c.IdEstadoCita == 1 || c.IdEstadoCita == 2) &&
            c.FechaServicioPactada.Date == fechaPactada.Date &&
            c.FechaServicioPactada.Hour == fechaPactada.Hour &&
            c.FechaServicioPactada.Minute == fechaPactada.Minute);

        if (turnoOcupado)
        {
            return "El profesional ya tiene otra cita agendada en esa misma fecha y horario.";
        }

        return null;
    }

    private static string ObtenerNombreDia(byte dia) => dia switch
    {
        0 => "Domingo",
        1 => "Lunes",
        2 => "Martes",
        3 => "Miércoles",
        4 => "Jueves",
        5 => "Viernes",
        6 => "Sábado",
        _ => $"Día {dia}"
    };

    private async Task<List<CitaResponseDto>> MapearListaADtoAsync(IEnumerable<Cita> citas)
    {
        var listaCitas = citas.ToList();
        if (listaCitas.Count == 0)
            return new List<CitaResponseDto>();

        var usuariosPorId = (await _unitOfWork.Usuarios.ObtenerTodosAsync())
            .ToDictionary(u => u.IdUsuario);
        var estadosPorId = (await _unitOfWork.EstadosCita.ObtenerTodosAsync())
            .ToDictionary(e => e.IdEstadoCita, e => e.Nombre);

        return listaCitas.Select(c =>
        {
            usuariosPorId.TryGetValue(c.IdUsuarioCliente, out var cliente);
            usuariosPorId.TryGetValue(c.IdUsuarioProfesional, out var profesional);
            var nombreEstado = estadosPorId.TryGetValue(c.IdEstadoCita, out var estNombre)
                ? estNombre
                : ResolverNombreEstadoFallback(c.IdEstadoCita);

            return new CitaResponseDto
            {
                IdCita = c.IdCita,
                IdUsuarioCliente = c.IdUsuarioCliente,
                NombreCliente = cliente != null ? $"{cliente.Nombre} {cliente.Apellido}".Trim() : string.Empty,
                EmailCliente = cliente?.Email ?? string.Empty,
                TelefonoCliente = cliente?.Telefono ?? string.Empty,
                IdUsuarioProfesional = c.IdUsuarioProfesional,
                NombreProfesional = profesional != null ? $"{profesional.Nombre} {profesional.Apellido}".Trim() : string.Empty,
                EmailProfesional = profesional?.Email ?? string.Empty,
                TelefonoProfesional = profesional?.Telefono ?? string.Empty,
                IdEstadoCita = c.IdEstadoCita,
                NombreEstado = nombreEstado,
                FechaSolicitud = c.FechaSolicitud,
                FechaServicioPactada = c.FechaServicioPactada,
                DescripcionProblema = c.DescripcionProblema,
                DireccionServicio = c.DireccionServicio,
                FechaRespuesta = c.FechaRespuesta
            };
        }).ToList();
    }

    private static string ResolverNombreEstadoFallback(int idEstado) => idEstado switch
    {
        1 => "Pendiente",
        2 => "Confirmada",
        3 => "Cancelada",
        4 => "Completada",
        _ => "Desconocido"
    };
}