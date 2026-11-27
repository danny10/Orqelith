using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace OrqelithAuth.Modules.Auditoria.Entities;

[Microsoft.EntityFrameworkCore.Index(nameof(OrganizacionId), nameof(CreadaUtc), nameof(Id), Name = "IX_AuditoriaAuth_ORG_FECHA_ID")]
[Table("AuditoriaAuth")]
public sealed class AuditEvent
{
    [Key, Column("AUDITORIA_ID")] public Guid Id { get; set; } = Guid.NewGuid();
    [Column("ACTOR_ID")]
    public Guid? ActorId
    {
        get; set;
    }
    [Column("ORGANIZACION_ID")]
    public Guid? OrganizacionId
    {
        get; set;
    }
    [Required, MaxLength(90), Column("ACCION")] public string Accion { get; set; } = "";
    [MaxLength(100), Column("REFERENCIA")]
    public string? Referencia
    {
        get; set;
    }
    [Column("CREADA_UTC")] public DateTimeOffset CreadaUtc { get; set; } = DateTimeOffset.UtcNow;

    // Datos adicionales; los registros anteriores conservan sus valores.
    [MaxLength(60), Column("ENTIDAD")]
    public string? Entidad
    {
        get; set;
    }
    [MaxLength(100), Column("ENTIDAD_ID")]
    public string? EntidadId
    {
        get; set;
    }
    [Column("VALORES_ANTERIORES")]
    public string? ValoresAnteriores
    {
        get; set;
    }
    [Column("VALORES_NUEVOS")]
    public string? ValoresNuevos
    {
        get; set;
    }
    [MaxLength(1000), Column("CAMPOS_MODIFICADOS")]
    public string? CamposModificados
    {
        get; set;
    }
    [MaxLength(500), Column("MOTIVO")]
    public string? Motivo
    {
        get; set;
    }
    [MaxLength(100), Column("TRANSACTION_ID")]
    public string? TransactionId
    {
        get; set;
    }
}
