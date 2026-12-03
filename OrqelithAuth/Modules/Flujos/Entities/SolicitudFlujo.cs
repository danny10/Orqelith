using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrqelithAuth.Modules.Flujos.Entities;

[Table("SolicitudFlujo")]
public sealed class SolicitudFlujo
{
    [Column("ORGANIZACION_ID")]
    public Guid OrganizacionId
    {
        get; set;
    }
    [Column("SOLICITUD_ID")]
    public Guid Id
    {
        get; set;
    }
    [Required, MaxLength(40), Column("REGLA_CODIGO")] public string ReglaCodigo { get; set; } = "";
    [Column("REGLA_VERSION")]
    public Guid ReglaVersion
    {
        get; set;
    }
    [Required, MaxLength(180), Column("REGLA_NOMBRE")] public string ReglaNombre { get; set; } = "";
    [Required, MaxLength(180), Column("TITULO")] public string Titulo { get; set; } = "";
    [Required, MaxLength(500), Column("MOTIVO")] public string Motivo { get; set; } = "";
    [MaxLength(500), Column("MOTIVO_RESOLUCION")]
    public string? MotivoResolucion
    {
        get; set;
    }
    [Column("SOLICITANTE_ID")]
    public Guid SolicitanteId
    {
        get; set;
    }
    [Column("RESPONSABLE_ID")]
    public Guid ResponsableId
    {
        get; set;
    }
    [Column("SIGUIENTE_RESPONSABLE_ID")]
    public Guid? SiguienteResponsableId
    {
        get; set;
    }
    [Column("PRIMER_APROBADOR_ID")]
    public Guid? PrimerAprobadorId
    {
        get; set;
    }
    [Required, MaxLength(16), Column("ESTADO")] public string Estado { get; set; } = FlujoStatus.Pending;
    [ConcurrencyCheck, Column("VERSION")] public Guid Version { get; set; } = Guid.NewGuid();
    [Column("CREADA_UTC")] public DateTimeOffset CreadaUtc { get; set; } = DateTimeOffset.UtcNow;
    [Column("RESUELTA_UTC")]
    public DateTimeOffset? ResueltaUtc
    {
        get; set;
    }
    [Column("RESUELTA_POR")]
    public Guid? ResueltaPor
    {
        get; set;
    }
}
