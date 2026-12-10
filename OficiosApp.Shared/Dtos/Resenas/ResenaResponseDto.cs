namespace OficiosApp.Shared.Dtos.Resenas;

public class ResenaResponseDto
{
    public int IdResena { get; set; }
    public int IdCita { get; set; }
    public int IdUsuarioCliente { get; set; }
    public string NombreCliente { get; set; } = string.Empty;
    public string EmailCliente { get; set; } = string.Empty;
    public int IdUsuarioProfesional { get; set; }
    public string NombreProfesional { get; set; } = string.Empty;
    public byte Puntuacion { get; set; }
    public string? Comentario { get; set; }
    public DateTime FechaCreacion { get; set; }
}