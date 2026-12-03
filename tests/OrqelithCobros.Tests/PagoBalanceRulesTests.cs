using System.Reflection;
using System.Runtime.ExceptionServices;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class PagoBalanceRulesTests
{
    private static readonly MethodInfo ValidateMethod = typeof(Cobro).Assembly
        .GetType("OrqelithCobros.Modules.Pagos.Rules.PagoRules", throwOnError: true)!
        .GetMethod("ValidateBalance", BindingFlags.Static | BindingFlags.NonPublic)!;

    private static void Validate(EstadoCobro state, decimal balance, decimal amount, bool total)
    {
        try
        {
            ValidateMethod.Invoke(null, new object[] { new Cobro { Estado = state, SaldoPendiente = balance }, amount, total });
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
        }
    }

    [Theory]
    [InlineData(EstadoCobro.Pendiente, 100, 100, true)]
    [InlineData(EstadoCobro.Parcial, 100, 99, false)]
    [InlineData(EstadoCobro.Pendiente, 100, 1, false)]
    public void ValidAmountPreservesBalanceRules(EstadoCobro state, int balance, int amount, bool total) =>
        Validate(state, balance, amount, total);

    [Theory]
    [InlineData(EstadoCobro.Anulado, 100, 1, false)]
    [InlineData(EstadoCobro.Pagado, 100, 1, false)]
    [InlineData(EstadoCobro.Pendiente, 0, 1, false)]
    [InlineData((EstadoCobro)99, 100, 1, false)]
    [InlineData(EstadoCobro.Parcial, 100, 101, false)]
    [InlineData(EstadoCobro.Parcial, 100, 99, true)]
    [InlineData(EstadoCobro.Parcial, 100, 100, false)]
    public void IncompatiblePaymentIsRejected(EstadoCobro state, int balance, int amount, bool total) =>
        Assert.Throws<ConflictException>(() => Validate(state, balance, amount, total));

    [Fact]
    public void InvalidPrecisionAndMagnitudeAreRejected()
    {
        foreach (var amount in new[] { 0m, -1m, 1.001m, 10000000000000000m })
            Assert.Throws<BusinessException>(() => Validate(EstadoCobro.Pendiente, 100, amount, false));
        Validate(EstadoCobro.Pendiente, 100, 0.01m, false);
    }
}
