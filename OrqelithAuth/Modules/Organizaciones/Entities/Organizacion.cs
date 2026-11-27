using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace OrqelithAuth.Modules.Organizaciones.Entities;

[Microsoft.EntityFrameworkCore.Index(nameof(Nombre), nameof(Id), Name = "IX_Organizacion_NOMBRE_ID")]
[Table("Organizacion")]
public sealed class Organizacion
{
    [Key, Column("ORGANIZACION_ID")] public Guid Id { get; set; } = Guid.NewGuid();
    [Required, MaxLength(180), Column("NOMBRE")] public string Nombre { get; set; } = string.Empty;
    [Column("ACTIVA")] public bool Activa { get; set; } = true;
    [Column("CREADA_UTC")] public DateTimeOffset CreadaUtc { get; set; } = DateTimeOffset.UtcNow;

    // Datos adicionales; los registros anteriores conservan sus valores.
    [MaxLength(250), Column("RAZON_SOCIAL")]
    public string? RazonSocial
    {
        get; set;
    }
    [MaxLength(180), Column("NOMBRE_COMERCIAL")]
    public string? NombreComercial
    {
        get; set;
    }
    [MaxLength(20), Column("TIPO_IDENTIFICACION")]
    public string? TipoIdentificacion
    {
        get; set;
    }
    [MaxLength(50), Column("NUMERO_IDENTIFICACION")]
    public string? NumeroIdentificacion
    {
        get; set;
    }
    [MaxLength(256), Column("CORREO_CORPORATIVO")]
    public string? CorreoCorporativo
    {
        get; set;
    }
    [MaxLength(30), Column("TELEFONO")]
    public string? Telefono
    {
        get; set;
    }
    [MaxLength(500), Column("SITIO_WEB")]
    public string? SitioWeb
    {
        get; set;
    }
    [MaxLength(2), Column("PAIS")]
    public string? Pais
    {
        get; set;
    }
    [MaxLength(100), Column("DEPARTAMENTO")]
    public string? Departamento
    {
        get; set;
    }
    [MaxLength(100), Column("CIUDAD")]
    public string? Ciudad
    {
        get; set;
    }
    [MaxLength(250), Column("DIRECCION")]
    public string? Direccion
    {
        get; set;
    }
    [MaxLength(20), Column("CODIGO_POSTAL")]
    public string? CodigoPostal
    {
        get; set;
    }
    [MaxLength(180), Column("REPRESENTANTE_LEGAL")]
    public string? RepresentanteLegal
    {
        get; set;
    }
    [MaxLength(500), Column("LOGOTIPO_URL")]
    public string? LogotipoUrl
    {
        get; set;
    }
    [MaxLength(3), Column("MONEDA")]
    public string? Moneda
    {
        get; set;
    }
    [MaxLength(100), Column("ZONA_HORARIA")]
    public string? ZonaHoraria
    {
        get; set;
    }
    [MaxLength(10), Column("IDIOMA")]
    public string? Idioma
    {
        get; set;
    }
    [Column("ACTUALIZADA_UTC")]
    public DateTimeOffset? ActualizadaUtc
    {
        get; set;
    }
    [Column("DESACTIVADA_UTC")]
    public DateTimeOffset? DesactivadaUtc
    {
        get; set;
    }
    [Column("DESACTIVADA_POR")]
    public Guid? DesactivadaPor
    {
        get; set;
    }
    [MaxLength(500), Column("MOTIVO_DESACTIVACION")]
    public string? MotivoDesactivacion
    {
        get; set;
    }
    [Timestamp, Column("ROW_VERSION")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
