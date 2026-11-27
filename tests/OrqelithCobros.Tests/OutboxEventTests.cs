using System.Text.Json;
using OrqelithCobros.Modules.Eventos.Entities;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCommon.Events;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class OutboxEventTests
{
    private static Pago Payment(Guid org) => new()
    {
        OrganizacionId = org,
        CobroId = Guid.NewGuid(),
        Monto = 25.25m,
        SaldoAnterior = 100m,
        SaldoPosterior = 74.75m,
        TipoMovimiento = TipoMovimientoPago.Abono,
        Referencia = "private-reference",
        Observacion = "private-note",
        MetodoPago = "private-method",
        RequestHash = "private-hash",
        ClaveIdempotencia = "private-key",
        UsuarioId = Guid.NewGuid()
    };

    [Fact]
    public void Abono_ContratoVersionadoYMinimizado()
    {
        var org = Guid.NewGuid();
        var pago = Payment(org);
        var evt = OutboxEvent.FromPayment(pago, org, "COP");
        Assert.Equal(pago.Id, evt.Id);
        Assert.Equal(org, evt.OrganizacionId);
        Assert.Equal(PaymentRecordedV1.EventType, evt.TipoEvento);
        Assert.Equal(pago.FechaCreacionUtc, evt.OcurridoUtc);
        Assert.Null(evt.PublicadoUtc);
        using var json = JsonDocument.Parse(evt.PayloadJson);
        var p = json.RootElement;
        Assert.Equal(7, p.EnumerateObject().Count());
        Assert.Equal(pago.Id, p.GetProperty("paymentId").GetGuid());
        Assert.Equal(pago.CobroId, p.GetProperty("chargeId").GetGuid());
        Assert.Equal("partial", p.GetProperty("movement").GetString());
        Assert.Equal("COP", p.GetProperty("currency").GetString());
        Assert.Equal(25.25m, p.GetProperty("amount").GetDecimal());
        Assert.Equal(100m, p.GetProperty("previousBalance").GetDecimal());
        Assert.Equal(74.75m, p.GetProperty("remainingBalance").GetDecimal());
        Assert.DoesNotContain("private-", evt.PayloadJson);
    }

    [Fact]
    public void PagoTotal_SaldoCero()
    {
        var org = Guid.NewGuid();
        var pago = Payment(org);
        pago.Monto = pago.SaldoAnterior;
        pago.SaldoPosterior = 0;
        pago.TipoMovimiento = TipoMovimientoPago.PagoTotal;
        using var json = JsonDocument.Parse(OutboxEvent.FromPayment(pago, org, "COP").PayloadJson);
        Assert.Equal("total", json.RootElement.GetProperty("movement").GetString());
    }

    [Fact]
    public void OtraOrganizacion_Rechazada()
    {
        var pago = Payment(Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() => OutboxEvent.FromPayment(pago, Guid.NewGuid(), "COP"));
    }

    [Fact]
    public void SaldoInconsistente_Rechazado()
    {
        var org = Guid.NewGuid();
        var pago = Payment(org);
        pago.SaldoPosterior = 90m;
        Assert.Throws<InvalidOperationException>(() => OutboxEvent.FromPayment(pago, org, "COP"));
    }

    [Fact]
    public void TipoIncompatible_Rechazado()
    {
        var org = Guid.NewGuid();
        var pago = Payment(org);
        pago.TipoMovimiento = TipoMovimientoPago.PagoTotal;
        Assert.Throws<InvalidOperationException>(() => OutboxEvent.FromPayment(pago, org, "COP"));
    }
}
