using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OficiosApp.Domain.Entities;

[Table("PROVINCIAS")]
public class Provincia
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int IdProvincia { get; set; }

    [Required]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    public bool Activa { get; set; } = true;

    // Una provincia agrupa muchas ciudades (Zona)
    public virtual ICollection<Zona> Zonas { get; set; } = new List<Zona>();
}

