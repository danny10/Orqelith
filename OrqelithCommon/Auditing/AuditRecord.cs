using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace OrqelithCommon.Auditing;

[Microsoft.EntityFrameworkCore.Index(nameof(OrganizacionId), nameof(FechaUtc), nameof(Id), Name = "IX_AuditoriaOperaciones_ORG_FECHA_ID")]
[Table("AuditoriaOperaciones")]
public sealed class AuditRecord
{
    [Key, Column("AUDITORIA_ID")] public Guid Id { get; set; } = Guid.NewGuid();
    [Column("ORGANIZACION_ID")]
    public Guid OrganizacionId
    {
        get; set;
    }
    [Column("ACTOR_ID")]
    public Guid? ActorId
    {
        get; set;
    }
    [Required, MaxLength(40), Column("OPERACION")] public string Operacion { get; set; } = "";
    [Required, MaxLength(60), Column("TIPO_REGISTRO")] public string TipoRegistro { get; set; } = "";
    [Column("REGISTRO_ID")]
    public Guid RegistroId
    {
        get; set;
    }
    [Column("FECHA_UTC")] public DateTimeOffset FechaUtc { get; set; } = DateTimeOffset.UtcNow;
}
