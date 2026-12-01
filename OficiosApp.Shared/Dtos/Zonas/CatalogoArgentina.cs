namespace OficiosApp.Shared.Dtos.Zonas;

/// <summary>
/// Catálogo base reutilizable de las 24 jurisdicciones argentinas y localidades de La Pampa.
/// Sirve como semilla oficial en DataSeeder y como respaldo en clientes si la API remota aún no fue redesplegada.
/// </summary>
public static class CatalogoArgentina
{
    public static readonly string[] Provincias =
    {
        "Buenos Aires", "Catamarca", "Chaco", "Chubut", "Ciudad Autónoma de Buenos Aires",
        "Córdoba", "Corrientes", "Entre Ríos", "Formosa", "Jujuy", "La Pampa", "La Rioja",
        "Mendoza", "Misiones", "Neuquén", "Río Negro", "Salta", "San Juan", "San Luis",
        "Santa Cruz", "Santa Fe", "Santiago del Estero", "Tierra del Fuego", "Tucumán"
    };

    public static readonly string[] CiudadesLaPampa =
    {
        "Santa Rosa", "General Pico", "Toay", "Realicó", "Eduardo Castex", "General Acha",
        "25 de Mayo", "Macachín", "Victorica", "Intendente Alvear", "Ingeniero Luiggi",
        "Quemú Quemú", "Guatraché", "Catriló", "Winifreda", "Trenel", "Rancul",
        "Bernardo Larroudé", "Colonia Barón", "Embajador Martini", "Jacinto Aráuz",
        "Santa Isabel", "Alpachiri", "Lonquimay", "Anguil", "Uriburu", "Miguel Riglos",
        "Alta Italia", "Bernasconi", "Doblas", "Ataliva Roca", "Arata", "Caleufú",
        "Metileo", "Conhelo", "Parera", "Rucanelo", "Telén", "La Maruja", "Speluzzi",
        "Monte Nievas", "Luan Toro", "Puelches", "Limay Mahuida", "Santa Teresa",
        "Villa Mirasol", "Quehué", "Gobernador Duval", "Sarah", "Vértiz", "Dorila",
        "Falucho", "Mauricio Mayer", "Adolfo Van Praet", "Relmo", "Loventué",
        "Cuchillo Co", "La Humada", "Casa de Piedra", "Carro Quemado", "Algarrobo del Águila"
    };

    private static readonly HashSet<string> _setLaPampa =
        new(CiudadesLaPampa, StringComparer.OrdinalIgnoreCase);

    public static List<ProvinciaResponseDto> ObtenerProvinciasFallback() =>
        Provincias
            .Select((nombre, idx) => new ProvinciaResponseDto
            {
                IdProvincia = idx + 1,
                Nombre = nombre,
                Activa = true
            })
            .ToList();

    /// <summary>
    /// Si una zona proviene de una versión previa de la API sin provincia informada,
    /// completa Provincia/IdProvincia cuando coincide con una ciudad conocida de La Pampa.
    /// </summary>
    public static void EnriquecerZonasSinProvincia(
        IEnumerable<ZonaResponseDto> zonas,
        IReadOnlyList<ProvinciaResponseDto> provincias)
    {
        var laPampa = provincias.FirstOrDefault(p =>
            string.Equals(p.Nombre, "La Pampa", StringComparison.OrdinalIgnoreCase));

        var mapaPorId = provincias.ToDictionary(p => p.IdProvincia, p => p.Nombre);

        foreach (var z in zonas)
        {
            if (string.IsNullOrWhiteSpace(z.Provincia) &&
                z.IdProvincia.HasValue &&
                mapaPorId.TryGetValue(z.IdProvincia.Value, out var nomProv))
            {
                z.Provincia = nomProv;
            }

            if (string.IsNullOrWhiteSpace(z.Provincia) &&
                !string.IsNullOrWhiteSpace(z.Nombre) &&
                _setLaPampa.Contains(z.Nombre.Trim()) &&
                laPampa != null)
            {
                z.IdProvincia ??= laPampa.IdProvincia;
                z.Provincia = laPampa.Nombre;
            }
        }
    }
}

