using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Conciliacion;
using OrqelithCobros.Modules.Conciliacion.Services;
using OrqelithCobros.Modules.Eventos.Entities;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class ConciliacionTests
{
    private static Cobro Charge(decimal saldo, EstadoCobro estado) => new()
    {
        OrganizacionId = Guid.NewGuid(),
        ValorTotal = 100m,
        SaldoPendiente = saldo,
        Moneda = "COP",
        Estado = estado
    };
    private static Pago Payment(Cobro c, decimal anterior, decimal posterior) => new()
    {
        OrganizacionId = c.OrganizacionId,
        CobroId = c.Id,
        SaldoAnterior = anterior,
        SaldoPosterior = posterior,
        Monto = anterior - posterior,
        TipoMovimiento = posterior == 0 ? TipoMovimientoPago.PagoTotal : TipoMovimientoPago.Abono
    };
    private static Dictionary<Guid, OutboxEvent> Events(Cobro c, params Pago[] pagos) =>
        pagos.ToDictionary(p => p.Id, p => OutboxEvent.FromPayment(p, c.OrganizacionId!.Value, c.Moneda));

    [Fact]
    public void SinMovimientos_NoRequiereEvento()
    {
        var c = Charge(100m, EstadoCobro.Pendiente);
        var result = ConciliacionRules.Evaluate(c, [], Events(c));
        Assert.True(result.LibroConsistente);
        Assert.True(result.EventosValidos);
        Assert.False(result.RequiereRevision);
    }

    [Fact]
    public void AbonoYPagoTotal_OrdenDeCadenaNoDependeDeHora()
    {
        var c = Charge(0m, EstadoCobro.Pagado);
        var a = Payment(c, 100m, 70m);
        var b = Payment(c, 70m, 0m);
        b.FechaCreacionUtc = a.FechaCreacionUtc.AddSeconds(-2);
        var result = ConciliacionRules.Evaluate(c, [b, a], Events(c, a, b));
        Assert.True(result.LibroConsistente);
        Assert.True(result.EventosValidos);
        Assert.False(result.RequiereRevision);
        Assert.Equal(100m, result.TotalMovimientos);
        Assert.Equal(2, result.EventosPendientes);
    }

    [Fact]
    public void SaldoIncorrecto_IdentificaDiferenciaSinModificarCobro()
    {
        var c = Charge(80m, EstadoCobro.Parcial);
        var p = Payment(c, 100m, 70m);
        var result = ConciliacionRules.Evaluate(c, [p], Events(c, p));
        Assert.False(result.LibroConsistente);
        Assert.True(result.RequiereRevision);
        Assert.Equal(70m, result.SaldoCalculado);
        Assert.Equal(80m, c.SaldoPendiente);
        Assert.Contains(result.Hallazgos, h => h.Codigo == "SALDO_NO_CONCILIADO");
    }

    [Fact]
    public void TotalCoincidePeroCadenaDiscontinua_DetectaError()
    {
        var c = Charge(50m, EstadoCobro.Parcial);
        var a = Payment(c, 100m, 70m);
        var b = Payment(c, 90m, 70m);
        var result = ConciliacionRules.Evaluate(c, [a, b], Events(c, a, b));
        Assert.Equal(50m, result.SaldoCalculado);
        Assert.False(result.LibroConsistente);
        Assert.Contains(result.Hallazgos, h => h.Codigo == "CADENA_SALDOS_DISCONTINUA");
    }

    [Fact]
    public void EventoAusente_NoAfirmaCorrupcionHistorica()
    {
        var c = Charge(70m, EstadoCobro.Parcial);
        var p = Payment(c, 100m, 70m);
        var result = ConciliacionRules.Evaluate(c, [p], Events(c));
        Assert.True(result.LibroConsistente);
        Assert.False(result.EventosValidos);
        Assert.True(result.RequiereRevision);
        Assert.Equal(1, result.EventosSinRegistro);
        Assert.Equal("EVENTO_AUSENTE_ORIGEN_NO_DETERMINADO", Assert.Single(result.Hallazgos).Codigo);
    }

    [Fact]
    public void EventoConMontoDistinto_DetectaContratoInconsistente()
    {
        var c = Charge(70m, EstadoCobro.Parcial);
        var p = Payment(c, 100m, 70m);
        var events = Events(c, p);
        p.Monto = 40m;
        p.SaldoPosterior = 60m;
        c.SaldoPendiente = 60m;
        var result = ConciliacionRules.Evaluate(c, [p], events);
        Assert.True(result.LibroConsistente);
        Assert.False(result.EventosValidos);
        Assert.Contains(result.Hallazgos, h => h.Codigo == "EVENTO_CONTRATO_INCONSISTENTE");
    }

    [Fact]
    public void EstadoIncorrecto_DetectaError()
    {
        var c = Charge(70m, EstadoCobro.Pendiente);
        var p = Payment(c, 100m, 70m);
        var result = ConciliacionRules.Evaluate(c, [p], Events(c, p));
        Assert.False(result.LibroConsistente);
        Assert.Contains(result.Hallazgos, h => h.Codigo == "ESTADO_NO_CONCILIADO");
    }

    [Fact]
    public void Anulado_ExigeRevisionSinInventarReversion()
    {
        var c = Charge(100m, EstadoCobro.Anulado);
        var result = ConciliacionRules.Evaluate(c, [], Events(c));
        Assert.True(result.RequiereRevision);
        Assert.Contains(result.Hallazgos, h => h.Codigo == "COBRO_ANULADO_REVISION_MANUAL");
    }

    [Fact]
    public void Endpoint_ExigeAdministradorYAmbosPermisosLectura()
    {
        var attrs = typeof(ConciliacionController).GetCustomAttributes<AuthorizeAttribute>().ToArray();
        Assert.Contains(attrs, a => a.Roles == Roles.AdministradorEmpresa + "," + Roles.AdministradorGlobal);
        Assert.Contains(attrs, a => a.Policy == Permissions.CobrosRead);
        Assert.Contains(attrs, a => a.Policy == Permissions.PagosRead);
    }
}
