using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OficiosApp.Domain.Entities;

/// <summary>
/// Una "Zona" representa una CIUDAD/LOCALIDAD que pertenece a una Provincia.
/// Se mantiene el nombre de la tabla para no romper las relaciones con ProfesionalZona.
/// </summary>
[Table("ZONAS")]
public class Zona
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int IdZona { get; set; }

    [Required]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(10)]
    public string? CodigoPostal { get; set; }

    [Required]
    public bool Activa { get; set; } = true;

    // Nullable solo para compatibilidad con zonas (barrios) cargadas antes del cambio
    public int? IdProvincia { get; set; }

    // Propiedades de navegación
    public virtual Provincia? Provincia { get; set; }
    public virtual ICollection<ProfesionalZona> ProfesionalesZonas { get; set; } = new List<ProfesionalZona>();
}