namespace OficiosApp.Shared.Dtos.Citas.Response;

public class CitaResponseDto
{
    public int IdCita { get; set; }

    public int IdUsuarioCliente { get; set; }
    public string NombreCliente { get; set; } = string.Empty;
    public string EmailCliente { get; set; } = string.Empty;
    public string TelefonoCliente { get; set; } = string.Empty;

    public int IdUsuarioProfesional { get; set; }
    public string NombreProfesional { get; set; } = string.Empty;
    public string EmailProfesional { get; set; } = string.Empty;
    public string TelefonoProfesional { get; set; } = string.Empty;

    public int IdEstadoCita { get; set; }
    public string NombreEstado { get; set; } = string.Empty;

    public DateTime FechaSolicitud { get; set; }
    public DateTime FechaServicioPactada { get; set; }
    public string DescripcionProblema { get; set; } = string.Empty;
    public string DireccionServicio { get; set; } = string.Empty;
    public DateTime? FechaRespuesta { get; set; }
}