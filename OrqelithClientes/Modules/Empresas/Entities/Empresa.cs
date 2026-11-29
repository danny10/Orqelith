using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using OrqelithClientes.Modules.Personas.Entities;

namespace OrqelithClientes.Modules.Empresas.Entities;

/// <summary>Datos complementarios de la persona jurídica; Persona.Id es su ID de cliente.</summary>
[Table("Empresa")]
public sealed class Empresa
{
    [Key]
    [Column("PERSONA_ID")]
    public Guid PersonaId
    {
        get; set;
    }

    public Persona Persona { get; set; } = null!;

    [MaxLength(240)]
    [Column("NOMBRE_COMERCIAL")]
    public string? NombreComercial
    {
        get; set;
    }

    [MaxLength(180)]
    [Column("REPRESENTANTE_LEGAL")]
    public string? RepresentanteLegal
    {
        get; set;
    }

    [MaxLength(10)]
    [Column("ACTIVIDAD_ECONOMICA_CIIU")]
    public string? ActividadEconomicaCiiu
    {
        get; set;
    }

    [MaxLength(50)]
    [Column("MATRICULA_MERCANTIL")]
    public string? MatriculaMercantil
    {
        get; set;
    }

    [MaxLength(1)]
    [Column("DIGITO_VERIFICACION")]
    public string? DigitoVerificacion
    {
        get; set;
    }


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
