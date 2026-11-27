using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrqelithAuth.Modules.Estructura.Entities;

[Table("AsignacionSucursal")]
public sealed class AsignacionSucursal
{
    [Column("ORGANIZACION_ID")]
    public Guid OrganizacionId
    {
        get; set;
    }
    [Column("USUARIO_ID")]
    public Guid UsuarioId
    {
        get; set;
    }
    [Column("SUCURSAL_ID")]
    public Guid SucursalId
    {
        get; set;
    }
    [Column("ACTIVA")]
    public bool Activa
    {
        get; set;
    }
    [ConcurrencyCheck, Column("VERSION")] public Guid Version { get; set; } = Guid.NewGuid();
    [Column("ACTUALIZADA_UTC")] public DateTimeOffset ActualizadaUtc { get; set; } = DateTimeOffset.UtcNow;
}
