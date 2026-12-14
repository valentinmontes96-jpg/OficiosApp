using System.ComponentModel.DataAnnotations;

namespace OficiosApp.Shared.Dtos.Auth.Recuperacion;

public class SolicitarRecuperacionDto
{
    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingresá un correo electrónico válido.")]
    public string Email { get; set; } = string.Empty;
}

