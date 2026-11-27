using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrqelithAuth.Modules.Flujos.Entities;

[Table("ReglaFlujo")]
public sealed class ReglaFlujo
{
    [Column("ORGANIZACION_ID")]
    public Guid OrganizacionId
    {
        get; set;
    }
    [Required, MaxLength(40), Column("CODIGO")] public string Codigo { get; set; } = "";
    [Required, MaxLength(180), Column("NOMBRE")] public string Nombre { get; set; } = "";
    [Column("RESPONSABLE_ID")]
    public Guid ResponsableId
    {
        get; set;
    }
    [Column("SEGUNDO_RESPONSABLE_ID")]
    public Guid? SegundoResponsableId
    {
        get; set;
    }
    [Column("ACTIVA")] public bool Activa { get; set; } = true;
    [ConcurrencyCheck, Column("VERSION")] public Guid Version { get; set; } = Guid.NewGuid();
    [Column("ACTUALIZADA_UTC")] public DateTimeOffset ActualizadaUtc { get; set; } = DateTimeOffset.UtcNow;
}
