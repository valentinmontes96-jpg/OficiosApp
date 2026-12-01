namespace OficiosApp.Shared.Dtos.Zonas;

public class ZonaResponseDto
{
    public int IdZona { get; set; }

    /// <summary>Nombre de la ciudad/localidad.</summary>
    public string Nombre { get; set; } = string.Empty;
    public string? CodigoPostal { get; set; }
    public bool Activa { get; set; }

    public int? IdProvincia { get; set; }
    public string Provincia { get; set; } = string.Empty;

    /// <summary>Ejemplo: "Santa Rosa, La Pampa".</summary>
    public string NombreCompleto =>
        string.IsNullOrWhiteSpace(Provincia) ? Nombre : $"{Nombre}, {Provincia}";
}