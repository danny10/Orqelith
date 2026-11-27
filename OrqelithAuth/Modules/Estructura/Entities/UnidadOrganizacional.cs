using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrqelithAuth.Modules.Estructura.Entities;

[Table("UnidadOrganizacional")]
public sealed class UnidadOrganizacional
{
    [Key, Column("UNIDAD_ID")] public Guid Id { get; set; } = Guid.NewGuid();
    [Column("ORGANIZACION_ID")]
    public Guid OrganizacionId
    {
        get; set;
    }
    [Required, MaxLength(24), Column("TIPO")] public string Tipo { get; set; } = string.Empty;
    [Required, MaxLength(40), Column("CODIGO")] public string Codigo { get; set; } = string.Empty;
    [Required, MaxLength(180), Column("NOMBRE")] public string Nombre { get; set; } = string.Empty;
    [Column("ACTIVA")] public bool Activa { get; set; } = true;
    [ConcurrencyCheck, Column("VERSION")] public Guid Version { get; set; } = Guid.NewGuid();
    [Column("CREADA_UTC")] public DateTimeOffset CreadaUtc { get; set; } = DateTimeOffset.UtcNow;
    [Column("ACTUALIZADA_UTC")]
    public DateTimeOffset? ActualizadaUtc
    {
        get; set;
    }
}
