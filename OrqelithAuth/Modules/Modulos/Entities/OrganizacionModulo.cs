using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrqelithAuth.Modules.Modulos.Entities;

[Table("OrganizacionModulo")]
public sealed class OrganizacionModulo
{
    [Column("ORGANIZACION_ID")]
    public Guid OrganizacionId
    {
        get; set;
    }
    [Required, MaxLength(64), Column("MODULO_CODIGO")] public string ModuloCodigo { get; set; } = string.Empty;
    [Column("ADMITE_ALTAS")]
    public bool AdmiteAltas
    {
        get; set;
    }
    [ConcurrencyCheck, Column("VERSION")]
    public Guid Version
    {
        get; set;
    }
    [Column("ACTUALIZADA_UTC")]
    public DateTimeOffset ActualizadaUtc
    {
        get; set;
    }
}
