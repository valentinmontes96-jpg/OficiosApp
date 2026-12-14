using Microsoft.Extensions.Logging;
using OficiosApp.Application.Interfaces;
using OficiosApp.Domain.Entities;
using OficiosApp.Domain.Interfaces;
using OficiosApp.Shared.Dtos.Base;
using OficiosApp.Shared.Dtos.Profesionales;

namespace OficiosApp.Application.Services;

public class ProfesionalService : IProfesionalService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ProfesionalService> _logger;

    public ProfesionalService(IUnitOfWork unitOfWork, ILogger<ProfesionalService> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<BaseResponse<IEnumerable<ProfesionalResponseDto>>> ObtenerTodosAsync()
    {
        var usuarios = await _unitOfWork.Usuarios.ObtenerTodosAsync();
        var profesionales = await _unitOfWork.Profesionales.ObtenerTodosAsync();
        var relCategorias = await _unitOfWork.ProfesionalesCategorias.ObtenerTodosAsync();
        var relZonas = await _unitOfWork.ProfesionalesZonas.ObtenerTodosAsync();
        var fotos = await _unitOfWork.FotosPortfolio.ObtenerTodosAsync();
        var citas = await _unitOfWork.Citas.ObtenerTodosAsync();
        var resenas = await _unitOfWork.Resenas.ObtenerTodosAsync();

        var usuariosPorId = usuarios.ToDictionary(u => u.IdUsuario);
        var profPorId = profesionales.ToDictionary(p => p.IdUsuario);

        var fotoPerfilPorProf = fotos
            .Where(f => string.Equals(f.Descripcion?.Trim(), FotoPortfolioService.TagFotoPerfil, StringComparison.OrdinalIgnoreCase))
            .GroupBy(f => f.IdUsuarioProfesional)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.FechaCarga).First().ImagenUrl);

        var resenaPorCita = resenas.ToDictionary(r => r.IdCita);
        var puntajesPorProf = citas
            .Where(c => resenaPorCita.ContainsKey(c.IdCita))
            .GroupBy(c => c.IdUsuarioProfesional)
            .ToDictionary(
                g => g.Key,
                g => g.Select(c => (int)resenaPorCita[c.IdCita].Puntuacion).ToList());

        var catsPorProf = relCategorias
            .GroupBy(pc => pc.IdUsuarioProfesional)
            .ToDictionary(g => g.Key, g => g.Select(pc => pc.IdCategoria).Distinct().ToList());

        var zonasPorProf = relZonas
            .GroupBy(pz => pz.IdUsuarioProfesional)
            .ToDictionary(g => g.Key, g => g.Select(pz => pz.IdZona).Distinct().ToList());

        // Incluir todos los registros de PROFESIONALES + usuarios activos con rol Profesional (IdRol == 3)
        // aunque todavía no hayan editado su biografía/tarifa.
        var idsProfesionales = profPorId.Keys
            .Union(usuarios.Where(u => u.Activo && u.IdRol == 3).Select(u => u.IdUsuario))
            .Distinct();

        var lista = new List<ProfesionalResponseDto>();

        foreach (var idUsuario in idsProfesionales)
        {
            if (usuariosPorId.TryGetValue(idUsuario, out var usuario) && !usuario.Activo)
                continue;

            profPorId.TryGetValue(idUsuario, out var prof);
            catsPorProf.TryGetValue(idUsuario, out var idsCats);
            zonasPorProf.TryGetValue(idUsuario, out var idsZonas);
            fotoPerfilPorProf.TryGetValue(idUsuario, out var fotoPerfil);
            puntajesPorProf.TryGetValue(idUsuario, out var puntajes);

            lista.Add(new ProfesionalResponseDto
            {
                IdUsuario = idUsuario,
                Nombre = usuario?.Nombre ?? string.Empty,
                Apellido = usuario?.Apellido ?? string.Empty,
                Biografia = prof?.Biografia,
                TarifaBase = prof?.TarifaBase,
                DisponibleUrgencia = prof?.DisponibleUrgencia ?? false,
                UltimaActualizacionDisponibilidad = prof?.UltimaActualizacionDisponibilidad,
                FotoPerfilUrl = fotoPerfil,
                PromedioCalificacion = puntajes != null && puntajes.Count > 0 ? Math.Round(puntajes.Average(), 1) : null,
                TotalResenas = puntajes?.Count ?? 0,
                IdsCategorias = idsCats ?? new List<int>(),
                IdsZonas = idsZonas ?? new List<int>()
            });
        }

        return new BaseResponse<IEnumerable<ProfesionalResponseDto>>
        {
            Success = true,
            Data = lista.OrderByDescending(p => p.DisponibleUrgencia).ThenBy(p => p.Nombre).ToList()
        };
    }

    public async Task<BaseResponse<ProfesionalResponseDto>> ObtenerPorIdAsync(int idUsuario)
    {
        var usuario = await _unitOfWork.Usuarios.ObtenerPorIdAsync(idUsuario);
        var profesional = await _unitOfWork.Profesionales.ObtenerPorIdAsync(idUsuario);

        if (profesional == null && (usuario == null || !usuario.Activo))
            return new BaseResponse<ProfesionalResponseDto> { Success = false, ErrorMessage = "Profesional no encontrado." };

        var relCategorias = await _unitOfWork.ProfesionalesCategorias.BuscarAsync(pc => pc.IdUsuarioProfesional == idUsuario);
        var relZonas = await _unitOfWork.ProfesionalesZonas.BuscarAsync(pz => pz.IdUsuarioProfesional == idUsuario);
        var fotosPro = await _unitOfWork.FotosPortfolio.BuscarAsync(f => f.IdUsuarioProfesional == idUsuario);
        var fotoPerfil = fotosPro
            .Where(f => string.Equals(f.Descripcion?.Trim(), FotoPortfolioService.TagFotoPerfil, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => f.FechaCarga)
            .Select(f => f.ImagenUrl)
            .FirstOrDefault();

        var citasPro = await _unitOfWork.Citas.BuscarAsync(c => c.IdUsuarioProfesional == idUsuario);
        var idsCitasPro = citasPro.Select(c => c.IdCita).ToHashSet();
        var todasResenas = await _unitOfWork.Resenas.ObtenerTodosAsync();
        var puntajes = todasResenas.Where(r => idsCitasPro.Contains(r.IdCita)).Select(r => (int)r.Puntuacion).ToList();

        var dto = new ProfesionalResponseDto
        {
            IdUsuario = idUsuario,
            Nombre = usuario?.Nombre ?? string.Empty,
            Apellido = usuario?.Apellido ?? string.Empty,
            Biografia = profesional?.Biografia,
            TarifaBase = profesional?.TarifaBase,
            DisponibleUrgencia = profesional?.DisponibleUrgencia ?? false,
            UltimaActualizacionDisponibilidad = profesional?.UltimaActualizacionDisponibilidad,
            FotoPerfilUrl = fotoPerfil,
            PromedioCalificacion = puntajes.Count > 0 ? Math.Round(puntajes.Average(), 1) : null,
            TotalResenas = puntajes.Count,
            IdsCategorias = relCategorias.Select(pc => pc.IdCategoria).Distinct().ToList(),
            IdsZonas = relZonas.Select(pz => pz.IdZona).Distinct().ToList()
        };

        return new BaseResponse<ProfesionalResponseDto> { Success = true, Data = dto };
    }

    public async Task<BaseResponse<ProfesionalResponseDto>> ActualizarPerfilAsync(int idUsuario, ActualizarProfesionalDto dto)
    {
        var profesional = await _unitOfWork.Profesionales.ObtenerPorIdAsync(idUsuario);
        bool esNuevo = false;

        if (profesional == null)
        {
            profesional = new Profesional { IdUsuario = idUsuario };
            esNuevo = true;
        }

        bool cambioUrgencia = profesional.DisponibleUrgencia != dto.DisponibleUrgencia;

        profesional.Biografia = dto.Biografia;
        profesional.TarifaBase = dto.TarifaBase;
        profesional.DisponibleUrgencia = dto.DisponibleUrgencia;
        profesional.UltimaActualizacionDisponibilidad = DateTime.UtcNow;

        if (esNuevo)
            await _unitOfWork.Profesionales.AgregarAsync(profesional);
        else
            _unitOfWork.Profesionales.Actualizar(profesional);

        await _unitOfWork.GuardarCambiosAsync();

        if (cambioUrgencia)
            _logger.LogInformation("Profesional {Id} cambió su disponibilidad de urgencia a {Estado}", idUsuario, dto.DisponibleUrgencia);

        return await ObtenerPorIdAsync(idUsuario);
    }

    public async Task<BaseResponse<bool>> AsignarCategoriasAsync(int idUsuario, List<int> idsCategorias)
    {
        await AsegurarRegistroProfesionalAsync(idUsuario);

        // 1. Eliminar las relaciones actuales en la tabla puente desde base de datos
        var actuales = await _unitOfWork.ProfesionalesCategorias.BuscarAsync(pc => pc.IdUsuarioProfesional == idUsuario);
        foreach (var actual in actuales)
        {
            _unitOfWork.ProfesionalesCategorias.Eliminar(actual);
        }

        if (actuales.Count > 0)
        {
            await _unitOfWork.GuardarCambiosAsync();
        }

        // 2. Validar contra categorías existentes e insertar las nuevas sin duplicados
        var categoriasExistentes = await _unitOfWork.Categorias.ObtenerTodosAsync();
        var idsValidos = categoriasExistentes.Select(c => c.IdCategoria).ToHashSet();

        foreach (var idCat in (idsCategorias ?? new List<int>()).Distinct().Where(idsValidos.Contains))
        {
            await _unitOfWork.ProfesionalesCategorias.AgregarAsync(new ProfesionalCategoria
            {
                IdUsuarioProfesional = idUsuario,
                IdCategoria = idCat
            });
        }

        await _unitOfWork.GuardarCambiosAsync();

        _logger.LogInformation("Categorías actualizadas para el profesional {IdUsuario}. Total asignadas: {Cantidad}",
            idUsuario, idsCategorias?.Distinct().Count() ?? 0);

        return new BaseResponse<bool> { Success = true, Data = true };
    }

    public async Task<BaseResponse<bool>> AsignarZonasAsync(int idUsuario, List<int> idsZonas)
    {
        await AsegurarRegistroProfesionalAsync(idUsuario);

        // 1. Eliminar las relaciones actuales en la tabla puente desde base de datos
        var actuales = await _unitOfWork.ProfesionalesZonas.BuscarAsync(pz => pz.IdUsuarioProfesional == idUsuario);
        foreach (var actual in actuales)
        {
            _unitOfWork.ProfesionalesZonas.Eliminar(actual);
        }

        if (actuales.Count > 0)
        {
            await _unitOfWork.GuardarCambiosAsync();
        }

        // 2. Validar contra zonas existentes e insertar las nuevas sin duplicados
        var zonasExistentes = await _unitOfWork.Zonas.ObtenerTodosAsync();
        var idsValidos = zonasExistentes.Select(z => z.IdZona).ToHashSet();

        foreach (var idZona in (idsZonas ?? new List<int>()).Distinct().Where(idsValidos.Contains))
        {
            await _unitOfWork.ProfesionalesZonas.AgregarAsync(new ProfesionalZona
            {
                IdUsuarioProfesional = idUsuario,
                IdZona = idZona
            });
        }

        await _unitOfWork.GuardarCambiosAsync();

        _logger.LogInformation("Ciudades actualizadas para el profesional {IdUsuario}. Total asignadas: {Cantidad}",
            idUsuario, idsZonas?.Distinct().Count() ?? 0);

        return new BaseResponse<bool> { Success = true, Data = true };
    }

    private async Task AsegurarRegistroProfesionalAsync(int idUsuario)
    {
        var profesional = await _unitOfWork.Profesionales.ObtenerPorIdAsync(idUsuario);
        if (profesional == null)
        {
            await _unitOfWork.Profesionales.AgregarAsync(new Profesional
            {
                IdUsuario = idUsuario,
                UltimaActualizacionDisponibilidad = DateTime.UtcNow
            });
            await _unitOfWork.GuardarCambiosAsync();
        }
    }
}