using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Entities;

[Index(nameof(OrganizacionId), nameof(FechaCreacionUtc), nameof(Id), Name = "IX_Persona_ORG_FECHA_ID")]
[Table("Persona")]
[Index(nameof(OrganizacionId), nameof(TipoDocumento), nameof(NumeroDocumento), IsUnique = true, Name = "IX_Persona_ORG_DOCUMENTO")]
public sealed class Persona
{
    [Key]
    [Column("PERSONA_ID")]
    public Guid Id { get; set; } = Guid.NewGuid();
    // NULL identifica registros antiguos pendientes de asignación, nunca son accesibles por API.
    // La propiedad siempre proviene del JWT; no se acepta en DTO ni cabeceras.
    [Column("PROPIETARIO_USUARIO_ID")]
    public Guid? PropietarioUsuarioId
    {
        get; set;
    }

    // NULL en datos heredados: cuarentena hasta que un administrador confirme la organización.
    [Column("ORGANIZACION_ID")]
    public Guid? OrganizacionId
    {
        get; set;
    }

    [Column("TIPO_PERSONA")]
    public TipoPersona TipoPersona
    {
        get; set;
    }

    [Required, MaxLength(15)]
    [Column("TIPO_DOCUMENTO")]
    public string TipoDocumento { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    [Column("NUMERO_DOCUMENTO")]
    public string NumeroDocumento { get; set; } = string.Empty;

    [MaxLength(ClienteFieldLimits.Nombres)]
    [Column("NOMBRES")]
    public string? Nombres
    {
        get; set;
    }

    [MaxLength(ClienteFieldLimits.Apellidos)]
    [Column("APELLIDOS")]
    public string? Apellidos
    {
        get; set;
    }

    [MaxLength(ClienteFieldLimits.RazonSocial)]
    [Column("RAZON_SOCIAL")]
    public string? RazonSocial
    {
        get; set;
    }

    [Required, MaxLength(256)]
    [Column("EMAIL")]
    public string Email { get; set; } = string.Empty;

    [MaxLength(30)]
    [Column("TELEFONO")]
    public string? Telefono
    {
        get; set;
    }

    [MaxLength(250)]
    [Column("DIRECCION")]
    public string? Direccion
    {
        get; set;
    }

    [MaxLength(100)]
    [Column("CIUDAD")]
    public string? Ciudad
    {
        get; set;
    }

    [MaxLength(100)]
    [Column("DEPARTAMENTO")]
    public string? Departamento
    {
        get; set;
    }

    [Required, MaxLength(80)]
    [Column("PAIS")]
    public string Pais { get; set; } = "Colombia";


    [Column("ACTIVO")]
    public bool Activo { get; set; } = true;
    [Column("FECHA_CREACION_UTC")]
    public DateTimeOffset FechaCreacionUtc { get; set; } = DateTimeOffset.UtcNow;
    [Timestamp]
    [Column("ROW_VERSION")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    [Column("FECHA_ACTUALIZACION_UTC")]
    public DateTimeOffset? FechaActualizacionUtc
    {
        get; set;
    }
}
