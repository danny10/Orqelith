using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace OrqelithCobros.Modules.Cobros.Entities;

[Table("IdempotencyRecord")]
[Index(nameof(OrganizacionId), nameof(UsuarioId), nameof(Clave), IsUnique = true, Name = "IX_IdempotencyRecord_ORG_USUARIO_CLAVE")]
public sealed class IdempotencyRecord
{
    [Key]
    [Column("IDEMPOTENCY_RECORD_ID")]
    public Guid Id { get; set; } = Guid.NewGuid();
    [Column("ORGANIZACION_ID")]
    public Guid? OrganizacionId
    {
        get; set;
    }
    [Column("USUARIO_ID")]
    public Guid UsuarioId
    {
        get; set;
    }

    [Required, MaxLength(128)]
    [Column("CLAVE")]
    public string Clave { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    [Column("REQUEST_HASH")]
    public string RequestHash { get; set; } = string.Empty;


    [Column("COBRO_ID")]
    public Guid CobroId
    {
        get; set;
    }
    public Cobro Cobro { get; set; } = null!;
    [Column("FECHA_CREACION_UTC")]
    public DateTimeOffset FechaCreacionUtc { get; set; } = DateTimeOffset.UtcNow;
}
