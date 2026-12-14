using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OficiosApp.Application.Interfaces;
using OficiosApp.Shared.Dtos.Base;
using OficiosApp.Shared.Dtos.Portfolio;

namespace OficiosApp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FotosPortfolioController : ControllerBase
{
    private static readonly HashSet<string> ExtensionesPermitidas = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    private readonly IFotoPortfolioService _portfolioService;
    private readonly IWebHostEnvironment _env;

    public FotosPortfolioController(IFotoPortfolioService portfolioService, IWebHostEnvironment env)
    {
        _portfolioService = portfolioService;
        _env = env;
    }

    [HttpGet("archivo/{nombreArchivo}")]
    [AllowAnonymous]
    public IActionResult ObtenerArchivo(string nombreArchivo)
    {
        var nombreSeguro = Path.GetFileName(nombreArchivo);
        if (string.IsNullOrWhiteSpace(nombreSeguro))
            return NotFound();

        var carpetaUploads = ObtenerCarpetaUploads();
        var rutaCompleta = Path.Combine(carpetaUploads, nombreSeguro);
        if (!System.IO.File.Exists(rutaCompleta))
            return NotFound();

        var ext = Path.GetExtension(nombreSeguro).ToLowerInvariant();
        var contentType = ext switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            _ => "image/jpeg"
        };

        return PhysicalFile(rutaCompleta, contentType);
    }

    [HttpPost("subir-archivo")]
    [Authorize]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> SubirArchivo(IFormFile? archivo)
    {
        if (archivo == null || archivo.Length == 0)
        {
            return BadRequest(new BaseResponse<string>
            {
                Success = false,
                ErrorMessage = "No se recibió ningún archivo de imagen."
            });
        }

        if (archivo.Length > 5 * 1024 * 1024)
        {
            return BadRequest(new BaseResponse<string>
            {
                Success = false,
                ErrorMessage = "La imagen no puede superar los 5 MB."
            });
        }

        var extension = Path.GetExtension(archivo.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !ExtensionesPermitidas.Contains(extension))
        {
            return BadRequest(new BaseResponse<string>
            {
                Success = false,
                ErrorMessage = "Formato no válido. Usá imágenes JPG, PNG, WEBP o GIF."
            });
        }

        var carpetaUploads = ObtenerCarpetaUploads();
        Directory.CreateDirectory(carpetaUploads);

        var nombreUnico = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var rutaCompleta = Path.Combine(carpetaUploads, nombreUnico);

        await using (var stream = new FileStream(rutaCompleta, FileMode.Create))
        {
            await archivo.CopyToAsync(stream);
        }

        // Forzar https en producción detrás de proxy inverso (MonsterASP)
        var esLocal = Request.Host.Host.Contains("localhost", StringComparison.OrdinalIgnoreCase) ||
                      Request.Host.Host.Contains("127.0.0.1", StringComparison.OrdinalIgnoreCase);
        var scheme = (Request.IsHttps || !esLocal) ? "https" : Request.Scheme;

        var urlPublica = $"{scheme}://{Request.Host}/api/fotosportfolio/archivo/{nombreUnico}";
        return Ok(new BaseResponse<string>
        {
            Success = true,
            Data = urlPublica
        });
    }

    private string ObtenerCarpetaUploads()
    {
        var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
            ? Path.Combine(_env.ContentRootPath, "wwwroot")
            : _env.WebRootPath;

        return Path.Combine(webRoot, "uploads");
    }

    [HttpGet("profesional/{idProfesional:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> ObtenerPorProfesional(int idProfesional)
    {
        var resultado = await _portfolioService.ObtenerPorProfesionalAsync(idProfesional);
        return Ok(resultado);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> ObtenerPorId(int id)
    {
        var resultado = await _portfolioService.ObtenerPorIdAsync(id);
        if (!resultado.Success)
            return NotFound(resultado);

        return Ok(resultado);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Agregar([FromBody] CrearFotoPortfolioDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var claimId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(claimId) || !int.TryParse(claimId, out int idUsuario))
            return Unauthorized("Token no válido.");

        var resultado = await _portfolioService.AgregarAsync(idUsuario, dto);
        if (!resultado.Success)
            return BadRequest(resultado);

        return CreatedAtAction(nameof(ObtenerPorId), new { id = resultado.Data!.IdFoto }, resultado);
    }

    [HttpPatch("{id:int}")]
    [Authorize]
    public async Task<IActionResult> ActualizarDescripcion(int id, [FromBody] ActualizarFotoPortfolioDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var claimId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(claimId) || !int.TryParse(claimId, out int idUsuario))
            return Unauthorized("Token no válido.");

        var resultado = await _portfolioService.ActualizarDescripcionAsync(id, idUsuario, dto);
        if (!resultado.Success)
            return BadRequest(resultado);

        return Ok(resultado);
    }

    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<IActionResult> Eliminar(int id)
    {
        var claimId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(claimId) || !int.TryParse(claimId, out int idUsuario))
            return Unauthorized("Token no válido.");

        var resultado = await _portfolioService.EliminarAsync(id, idUsuario);
        if (!resultado.Success)
            return NotFound(resultado);

        return Ok(resultado);
    }
}