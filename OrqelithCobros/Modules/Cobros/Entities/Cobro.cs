using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithCobros.Modules.Cobros.Entities;

[Index(nameof(OrganizacionId), nameof(PersonaId), nameof(FechaCreacionUtc), nameof(Id), Name = "IX_Cobro_ORG_PERSONA_FECHA_ID")]
[Table("Cobro")]
[Index(nameof(PersonaId))]
[Index(nameof(UsuarioId))]
public sealed class Cobro
{
    public const string DefaultCurrency = "COP";
    [Key]
    [Column("COBRO_ID")]
    public Guid Id { get; set; } = Guid.NewGuid();
    [Column("ORGANIZACION_ID")]
    public Guid? OrganizacionId
    {
        get; set;
    }
    [Column("PERSONA_ID")]
    public Guid PersonaId
    {
        get; set;
    }
    [Column("USUARIO_ID")]
    public Guid UsuarioId
    {
        get; set;
    }

    [Required, MaxLength(ClienteFieldLimits.NombreDisplay)]
    [Column("NOMBRE_CLIENTE")]
    public string NombreCliente { get; set; } = string.Empty;


    [Column("TIPO_COBRO")]
    public TipoCobro TipoCobro
    {
        get; set;
    }

    [Required, MaxLength(500)]
    [Column("DESCRIPCION")]
    public string Descripcion { get; set; } = string.Empty;

    [Precision(18, 2)]
    [Column("VALOR_TOTAL")]
    public decimal ValorTotal
    {
        get; set;
    }

    [Precision(18, 2)]
    [Column("SALDO_PENDIENTE")]
    public decimal SaldoPendiente
    {
        get; set;
    }

    [Required, MaxLength(3)]
    [Column("MONEDA")]
    public string Moneda { get; set; } = DefaultCurrency;


    [Column("ESTADO")]
    public EstadoCobro Estado { get; set; } = EstadoCobro.Pendiente;
    [Column("FECHA_VENCIMIENTO")]
    public DateOnly FechaVencimiento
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
