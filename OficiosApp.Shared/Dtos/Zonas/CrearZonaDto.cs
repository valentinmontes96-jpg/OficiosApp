using System.ComponentModel.DataAnnotations;

namespace OficiosApp.Shared.Dtos.Zonas;

public class CrearZonaDto
{
    [Required(ErrorMessage = "El nombre de la ciudad es obligatorio")]
    [MaxLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres")]
    public string Nombre { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Seleccioná una provincia")]
    public int IdProvincia { get; set; }

    [MaxLength(10, ErrorMessage = "El código postal no puede superar los 10 caracteres")]
    public string? CodigoPostal { get; set; }
}