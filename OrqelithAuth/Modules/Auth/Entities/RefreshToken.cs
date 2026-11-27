using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using OrqelithAuth.Modules.Users.Entities;

namespace OrqelithAuth.Modules.Auth.Entities;

[Table("RefreshToken")]
public sealed class RefreshToken
{
    [Key]
    [Column("REFRESH_TOKEN_ID")]
    public Guid Id { get; set; } = Guid.NewGuid();
    [Column("USUARIO_ID")]
    public Guid UsuarioId
    {
        get; set;
    }
    public Usuario Usuario { get; set; } = null!;
    [Required]
    [MaxLength(64)]
    [Column("TOKEN_HASH")]
    public string TokenHash { get; set; } = string.Empty;
    // Una sesión sobrevive a la rotación de tokens; los registros anteriores quedan auditables.
    // Nullable para los tokens heredados: se requiere nuevo login para abrir sesión protegida.
    [Column("SESION_ID")]
    public Guid? SesionId
    {
        get; set;
    }

    [Column("ORGANIZACION_ID")]
    public Guid? OrganizacionId
    {
        get; set;
    }
    [Column("CONTEXTO_ID")]
    public Guid? ContextoId
    {
        get; set;
    }
    [Column("MFA_VERIFICADA_UTC")]
    public DateTimeOffset? MfaVerificadaUtc
    {
        get; set;
    }
    // NULL en sesiones anteriores a la migracion: requieren un nuevo login (fail closed).
    [Column("INICIO_SESION_UTC")]
    public DateTimeOffset? InicioSesionUtc
    {
        get; set;
    }
    [Column("ULTIMA_ACTIVIDAD_UTC")]
    public DateTimeOffset? UltimaActividadUtc
    {
        get; set;
    }
    [Column("EXPIRA_UTC")]
    public DateTimeOffset ExpiraUtc
    {
        get; set;
    }
    [Column("REVOCADO_UTC")]
    public DateTimeOffset? RevocadoUtc
    {
        get; set;
    }
    [Column("FECHA_CREACION_UTC")]
    public DateTimeOffset FechaCreacionUtc { get; set; } = DateTimeOffset.UtcNow;
}
