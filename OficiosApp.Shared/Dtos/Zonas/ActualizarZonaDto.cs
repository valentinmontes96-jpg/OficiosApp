using System.ComponentModel.DataAnnotations;

namespace OficiosApp.Shared.Dtos.Zonas;

public class ActualizarZonaDto
{
    [Required(ErrorMessage = "El nombre de la ciudad es obligatorio")]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Seleccioná una provincia")]
    public int IdProvincia { get; set; }

    [MaxLength(10)]
    public string? CodigoPostal { get; set; }

    public bool Activa { get; set; }
}