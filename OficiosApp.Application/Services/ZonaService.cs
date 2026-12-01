using Microsoft.Extensions.Logging;
using OficiosApp.Application.Interfaces;
using OficiosApp.Domain.Entities;
using OficiosApp.Domain.Interfaces;
using OficiosApp.Shared.Dtos;
using OficiosApp.Shared.Dtos.Base;
using OficiosApp.Shared.Dtos.Zonas;

namespace OficiosApp.Application.Services;

/// <summary>
/// Gestiona las "zonas" del sistema, que son ciudades/localidades agrupadas por provincia.
/// </summary>
public class ZonaService : IZonaService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ZonaService> _logger;

    public ZonaService(IUnitOfWork unitOfWork, ILogger<ZonaService> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<BaseResponse<IEnumerable<ProvinciaResponseDto>>> ObtenerProvinciasAsync()
    {
        var provincias = await _unitOfWork.Provincias.ObtenerTodosAsync();

        var lista = provincias
            .Where(p => p.Activa)
            .OrderBy(p => p.Nombre)
            .Select(p => new ProvinciaResponseDto
            {
                IdProvincia = p.IdProvincia,
                Nombre = p.Nombre,
                Activa = p.Activa
            })
            .ToList();

        return new BaseResponse<IEnumerable<ProvinciaResponseDto>> { Success = true, Data = lista };
    }

    public async Task<BaseResponse<IEnumerable<ZonaResponseDto>>> ObtenerTodasAsync(bool soloActivas = true, int? idProvincia = null)
    {
        var zonas = await _unitOfWork.Zonas.ObtenerTodosAsync();
        var nombresProvincias = await ObtenerNombresProvinciasAsync();

        var query = zonas.AsEnumerable();
        if (soloActivas)
            query = query.Where(z => z.Activa);
        if (idProvincia.HasValue)
            query = query.Where(z => z.IdProvincia == idProvincia.Value);

        var lista = query
            .Select(z => MapearADto(z, nombresProvincias))
            .OrderBy(z => z.Provincia)
            .ThenBy(z => z.Nombre)
            .ToList();

        return new BaseResponse<IEnumerable<ZonaResponseDto>> { Success = true, Data = lista };
    }

    public async Task<BaseResponse<ZonaResponseDto>> ObtenerPorIdAsync(int idZona)
    {
        var zona = await _unitOfWork.Zonas.ObtenerPorIdAsync(idZona);

        if (zona == null)
            return new BaseResponse<ZonaResponseDto> { Success = false, ErrorMessage = "Ciudad no encontrada." };

        var nombresProvincias = await ObtenerNombresProvinciasAsync();
        return new BaseResponse<ZonaResponseDto> { Success = true, Data = MapearADto(zona, nombresProvincias) };
    }

    public async Task<BaseResponse<ZonaResponseDto>> CrearAsync(CrearZonaDto dto)
    {
        var provincia = await _unitOfWork.Provincias.ObtenerPorIdAsync(dto.IdProvincia);
        if (provincia == null)
            return new BaseResponse<ZonaResponseDto> { Success = false, ErrorMessage = "La provincia indicada no existe." };

        var nombre = dto.Nombre.Trim();
        var existentes = await _unitOfWork.Zonas.BuscarAsync(z => z.IdProvincia == dto.IdProvincia);
        if (existentes.Any(z => string.Equals(z.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
            return new BaseResponse<ZonaResponseDto>
            {
                Success = false,
                ErrorMessage = $"{nombre} ya está cargada en {provincia.Nombre}."
            };

        var nuevaZona = new Zona
        {
            Nombre = nombre,
            CodigoPostal = dto.CodigoPostal?.Trim(),
            IdProvincia = dto.IdProvincia,
            Activa = true
        };

        await _unitOfWork.Zonas.AgregarAsync(nuevaZona);
        await _unitOfWork.GuardarCambiosAsync();

        _logger.LogInformation("Nueva ciudad creada con ID {IdZona}: {Nombre}, {Provincia}", nuevaZona.IdZona, nuevaZona.Nombre, provincia.Nombre);

        return new BaseResponse<ZonaResponseDto>
        {
            Success = true,
            Data = MapearADto(nuevaZona, new Dictionary<int, string> { [provincia.IdProvincia] = provincia.Nombre })
        };
    }

    public async Task<BaseResponse<ZonaResponseDto>> ActualizarAsync(int idZona, ActualizarZonaDto dto)
    {
        var zona = await _unitOfWork.Zonas.ObtenerPorIdAsync(idZona);

        if (zona == null)
            return new BaseResponse<ZonaResponseDto> { Success = false, ErrorMessage = "Ciudad no encontrada." };

        var provincia = await _unitOfWork.Provincias.ObtenerPorIdAsync(dto.IdProvincia);
        if (provincia == null)
            return new BaseResponse<ZonaResponseDto> { Success = false, ErrorMessage = "La provincia indicada no existe." };

        var nombre = dto.Nombre.Trim();
        var existentes = await _unitOfWork.Zonas.BuscarAsync(z => z.IdProvincia == dto.IdProvincia && z.IdZona != idZona);
        if (existentes.Any(z => string.Equals(z.Nombre, nombre, StringComparison.OrdinalIgnoreCase)))
            return new BaseResponse<ZonaResponseDto>
            {
                Success = false,
                ErrorMessage = $"{nombre} ya está cargada en {provincia.Nombre}."
            };

        zona.Nombre = nombre;
        zona.CodigoPostal = dto.CodigoPostal?.Trim();
        zona.IdProvincia = dto.IdProvincia;
        zona.Activa = dto.Activa;

        _unitOfWork.Zonas.Actualizar(zona);
        await _unitOfWork.GuardarCambiosAsync();

        _logger.LogInformation("Ciudad con ID {IdZona} actualizada", idZona);

        return new BaseResponse<ZonaResponseDto>
        {
            Success = true,
            Data = MapearADto(zona, new Dictionary<int, string> { [provincia.IdProvincia] = provincia.Nombre })
        };
    }

    public async Task<BaseResponse<bool>> EliminarAsync(int idZona)
    {
        var zona = await _unitOfWork.Zonas.ObtenerPorIdAsync(idZona);

        if (zona == null)
            return new BaseResponse<bool> { Success = false, ErrorMessage = "Ciudad no encontrada." };

        // Borrado lógico para proteger la integridad con ProfesionalZona
        zona.Activa = false;
        _unitOfWork.Zonas.Actualizar(zona);
        await _unitOfWork.GuardarCambiosAsync();

        _logger.LogInformation("Ciudad con ID {IdZona} desactivada", idZona);

        return new BaseResponse<bool> { Success = true, Data = true };
    }

    private async Task<Dictionary<int, string>> ObtenerNombresProvinciasAsync()
    {
        var provincias = await _unitOfWork.Provincias.ObtenerTodosAsync();
        return provincias.ToDictionary(p => p.IdProvincia, p => p.Nombre);
    }

    private static ZonaResponseDto MapearADto(Zona z, IReadOnlyDictionary<int, string> nombresProvincias) => new()
    {
        IdZona = z.IdZona,
        Nombre = z.Nombre,
        CodigoPostal = z.CodigoPostal,
        Activa = z.Activa,
        IdProvincia = z.IdProvincia,
        Provincia = z.IdProvincia.HasValue && nombresProvincias.TryGetValue(z.IdProvincia.Value, out var nombre)
            ? nombre
            : string.Empty
    };
}