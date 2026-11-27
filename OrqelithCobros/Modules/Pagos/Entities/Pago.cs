using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Modules.Cobros.Entities;

namespace OrqelithCobros.Modules.Pagos.Entities;

// Pago y abono son movimientos del mismo libro: nunca sobrescribir un movimiento confirmado.
[Table("Pago")]
[Index(nameof(CobroId), nameof(FechaCreacionUtc))]
[Index(nameof(OrganizacionId), nameof(UsuarioId), nameof(ClaveIdempotencia), IsUnique = true, Name = "IX_Pago_ORG_USUARIO_CLAVE")]
public sealed class Pago
{
    [Key]
    [Column("PAGO_ID")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("ORGANIZACION_ID")]
    public Guid? OrganizacionId
    {
        get; set;
    }
    [Column("COBRO_ID")]
    public Guid CobroId
    {
        get; set;
    }

    [ForeignKey(nameof(CobroId))]
    public Cobro Cobro { get; set; } = null!;

    [Column("USUARIO_ID")]
    public Guid UsuarioId
    {
        get; set;
    }

    [Required, MaxLength(128)]
    [Column("CLAVE_IDEMPOTENCIA")]
    public string ClaveIdempotencia { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    [Column("REQUEST_HASH")]
    public string RequestHash { get; set; } = string.Empty;

    [Column("TIPO_MOVIMIENTO")]
    public TipoMovimientoPago TipoMovimiento
    {
        get; set;
    }

    [Precision(18, 2)]
    [Column("MONTO")]
    public decimal Monto
    {
        get; set;
    }

    [Precision(18, 2)]
    [Column("SALDO_ANTERIOR")]
    public decimal SaldoAnterior
    {
        get; set;
    }

    [Precision(18, 2)]
    [Column("SALDO_POSTERIOR")]
    public decimal SaldoPosterior
    {
        get; set;
    }

    [Required, MaxLength(30)]
    [Column("METODO_PAGO")]
    public string MetodoPago { get; set; } = string.Empty;

    [MaxLength(120)]
    [Column("REFERENCIA")]
    public string? Referencia
    {
        get; set;
    }

    [MaxLength(500)]
    [Column("OBSERVACION")]
    public string? Observacion
    {
        get; set;
    }

    [Column("FECHA_CREACION_UTC")]
    public DateTimeOffset FechaCreacionUtc { get; set; } = DateTimeOffset.UtcNow;
}
