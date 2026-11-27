using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrqelithCommon.Events;
using OrqelithCobros.Modules.Pagos.Entities;

namespace OrqelithCobros.Modules.Eventos.Entities;

[Table("OutboxEvent")]
[Index(nameof(PublicadoUtc), nameof(OcurridoUtc), nameof(Id), Name = "IX_Outbox_PUB_FECHA_ID")]
[Index(nameof(OrganizacionId), nameof(OcurridoUtc), nameof(Id), Name = "IX_Outbox_ORG_FECHA_ID")]
public sealed class OutboxEvent
{
    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web);

    private OutboxEvent()
    {
    }

    // Un único evento payment.recorded.v1 por pago. El ID del evento es el ID del movimiento.
    [Key, DatabaseGenerated(DatabaseGeneratedOption.None), Column("EVENTO_ID")]
    public Guid Id
    {
        get; private set;
    }
    [Column("ORGANIZACION_ID")]
    public Guid OrganizacionId
    {
        get; private set;
    }
    [Required, MaxLength(100), Column("TIPO_EVENTO")]
    public string TipoEvento { get; private set; } = string.Empty;
    [Required, Column("PAYLOAD_JSON")]
    public string PayloadJson { get; private set; } = string.Empty;
    [Column("OCURRIDO_UTC")]
    public DateTimeOffset OcurridoUtc
    {
        get; private set;
    }
    // Solo un futuro publicador confirmado podrá establecerlo. NULL = pendiente, no enviado.
    [Column("PUBLICADO_UTC")]
    public DateTimeOffset? PublicadoUtc
    {
        get; private set;
    }

    public static OutboxEvent FromPayment(Pago pago, Guid organizationId, string currency)
    {
        if (organizationId == Guid.Empty || pago.OrganizacionId != organizationId ||
            pago.Id == Guid.Empty || pago.CobroId == Guid.Empty || pago.Monto <= 0 ||
            pago.SaldoPosterior < 0 || pago.SaldoAnterior - pago.Monto != pago.SaldoPosterior ||
            currency is null || currency.Length != 3)
            throw new InvalidOperationException("Movimiento inválido para el evento de pago.");
        var movement = pago.TipoMovimiento switch
        {
            TipoMovimientoPago.PagoTotal when pago.SaldoPosterior == 0 => PaymentRecordedV1.Total,
            TipoMovimientoPago.Abono when pago.SaldoPosterior > 0 => PaymentRecordedV1.Partial,
            _ => throw new InvalidOperationException("Tipo de movimiento incompatible con el saldo.")
        };
        var payload = new PaymentRecordedV1(pago.Id, pago.CobroId, movement, currency,
            pago.Monto, pago.SaldoAnterior, pago.SaldoPosterior);
        return new OutboxEvent
        {
            Id = pago.Id,
            OrganizacionId = organizationId,
            TipoEvento = PaymentRecordedV1.EventType,
            OcurridoUtc = pago.FechaCreacionUtc,
            PayloadJson = JsonSerializer.Serialize(payload, PayloadOptions)
        };
    }
}
