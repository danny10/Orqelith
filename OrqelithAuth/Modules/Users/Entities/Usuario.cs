using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace OrqelithAuth.Modules.Users.Entities;

[Table("Usuario")]
public sealed class Usuario : IdentityUser<Guid>
{
    [Required]
    [MaxLength(180)]
    [Column("NOMBRE_COMPLETO")]
    public string NombreCompleto { get; set; } = string.Empty;
    [Column("PRIMER_NOMBRE")]
    [MaxLength(60)]
    public string? PrimerNombre
    {
        get; set;
    }
    [Column("SEGUNDO_NOMBRE")]
    [MaxLength(60)]
    public string? SegundoNombre
    {
        get; set;
    }
    [Column("PRIMER_APELLIDO")]
    [MaxLength(60)]
    public string? PrimerApellido
    {
        get; set;
    }
    [Column("SEGUNDO_APELLIDO")]
    [MaxLength(60)]
    public string? SegundoApellido
    {
        get; set;
    }
    [Column("PAIS_DOCUMENTO")]
    [MaxLength(2)]
    public string? PaisDocumento
    {
        get; set;
    }
    [Column("TIPO_DOCUMENTO")]
    [MaxLength(20)]
    public string? TipoDocumento
    {
        get; set;
    }
    [Column("NUMERO_DOCUMENTO")]
    [MaxLength(50)]
    public string? NumeroDocumento
    {
        get; set;
    }
    [Column("SEXO")]
    [MaxLength(20)]
    public string? Sexo
    {
        get; set;
    }
    [Column("FECHA_NACIMIENTO")]
    public DateOnly? FechaNacimiento
    {
        get; set;
    }
    [Column("PAIS_RESIDENCIA")]
    [MaxLength(2)]
    public string? PaisResidencia
    {
        get; set;
    }
    [Column("DEPARTAMENTO")]
    [MaxLength(100)]
    public string? Departamento
    {
        get; set;
    }
    [Column("CIUDAD")]
    [MaxLength(100)]
    public string? Ciudad
    {
        get; set;
    }
    [Column("DIRECCION")]
    [MaxLength(250)]
    public string? Direccion
    {
        get; set;
    }
    [Column("ACTIVACION_ADMINISTRATIVA")]
    public bool ActivacionAdministrativa
    {
        get; set;
    }
    [Column("CAMBIO_CONTRASENA_PENDIENTE")]
    public bool CambioContrasenaPendiente
    {
        get; set;
    }
    [NotMapped]
    public bool AccesoHabilitado => EmailConfirmed || ActivacionAdministrativa;
    // Exclusive personal admission is provisioned explicitly, never inferred from a private workspace.
    [Column("CUENTA_PERSONAL")]
    public bool CuentaPersonal
    {
        get; set;
    }
    [Column("SUSPENDIDO_POR_ORGANIZACION")]
    public bool SuspendidoPorOrganizacion
    {
        get; set;
    }
    [Column("ACTIVO")]
    public bool Activo { get; set; } = true;
    [System.Text.Json.Serialization.JsonIgnore]
    [Column("MFA_REPLAY_STATE"), MaxLength(4000)]
    public string? MfaReplayState
    {
        get; set;
    }
    [System.Text.Json.Serialization.JsonIgnore]
    [Column("MFA_RECOVERY_HASHES"), MaxLength(1000)]
    public string? MfaRecoveryHashes
    {
        get; set;
    }
    [Column("FECHA_CREACION_UTC")]
    public DateTimeOffset FechaCreacionUtc { get; set; } = DateTimeOffset.UtcNow;
}
