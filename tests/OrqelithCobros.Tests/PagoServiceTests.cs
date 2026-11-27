using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using Moq;
using OrqelithCobros.Modules.Pagos.Controllers;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Pagos.Dto;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCobros.Modules.Pagos.Repository;
using OrqelithCobros.Modules.Pagos.Services;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Constants;
using Xunit;

namespace OrqelithCobros.Tests;

public class PagoServiceTests
{
    private readonly Mock<IPagoRepository> _repositorio = new();
    private PagoService SUT() => new(_repositorio.Object);
    private readonly Guid _cobroId = Guid.NewGuid();
    private readonly Guid _usuarioId = Guid.NewGuid();
    private static RegistrarPagoDto Pago(decimal monto = 200000m) => new()
    {
        Monto = monto,
        MetodoPago = " transferEncia ",
        Referencia = " banco ",
        Observacion = " prueba "
    };

    [Theory]
    [InlineData("0")]
    [InlineData("-10")]
    [InlineData("1.234")]
    public async Task RegistrarAbono_MontoInvalido_Rechaza(string monto)
    {
        await Assert.ThrowsAsync<BusinessException>(() => SUT().RegistrarAbonoAsync(
            _cobroId, Pago(decimal.Parse(monto, CultureInfo.InvariantCulture)), _usuarioId, Guid.NewGuid().ToString()));
        _repositorio.Verify(x => x.RegistrarAsync(It.IsAny<Pago>(), It.IsAny<bool>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task RegistrarPago_ClaveIdempotenciaNoGuid_Rechaza()
    {
        await Assert.ThrowsAsync<BusinessException>(() => SUT().RegistrarPagoTotalAsync(
            _cobroId, Pago(), _usuarioId, "no-uuid"));
    }

    [Fact]
    public async Task RegistrarAbono_Valido_InvocaRepositorioConDatosNormalizados()
    {
        _repositorio.Setup(x => x.RegistrarAsync(It.IsAny<Pago>(), false, _usuarioId))
            .ReturnsAsync((Pago p, bool esPagoTotal, Guid usuario) =>
            {
                p.SaldoAnterior = 500000m;
                p.SaldoPosterior = 300000m;
                p.TipoMovimiento = TipoMovimientoPago.Abono;
                return p;
            });
        var respuesta = await SUT().RegistrarAbonoAsync(_cobroId, Pago(), _usuarioId, Guid.NewGuid().ToString());
        Assert.Equal(200000m, respuesta.Monto);
        Assert.Equal(300000m, respuesta.SaldoPosterior);
        _repositorio.Verify(x => x.RegistrarAsync(It.Is<Pago>(p => p.MetodoPago == "TRANSFERENCIA" &&
            p.Referencia == "banco" && p.Observacion == "prueba"), false, _usuarioId), Times.Once);
    }

    [Fact]
    public async Task RegistrarPagoTotal_EnviaModoPagoTotalAlRepositorio()
    {
        _repositorio.Setup(x => x.RegistrarAsync(It.IsAny<Pago>(), true, _usuarioId))
            .ReturnsAsync((Pago p, bool esPagoTotal, Guid usuario) =>
            {
                p.SaldoAnterior = 300000m;
                p.SaldoPosterior = 0;
                p.TipoMovimiento = TipoMovimientoPago.PagoTotal;
                return p;
            });
        var respuesta = await SUT().RegistrarPagoTotalAsync(_cobroId, Pago(300000m), _usuarioId, Guid.NewGuid().ToString());
        Assert.Equal(0, respuesta.SaldoPosterior);
        Assert.Equal(EstadoCobro.Pagado, respuesta.EstadoCobro);
    }

    [Fact]
    public async Task MismaClave_MismaSolicitud_RetornaMovimientoSinDuplicarlo()
    {
        var clave = Guid.NewGuid().ToString();
        var registrar = SUT();
        _repositorio.Setup(x => x.RegistrarAsync(It.IsAny<Pago>(), false, _usuarioId))
            .ReturnsAsync((Pago p, bool esPagoTotal, Guid usuario) =>
            {
                p.SaldoAnterior = 500000m;
                p.SaldoPosterior = 300000m;
                p.TipoMovimiento = TipoMovimientoPago.Abono;
                _repositorio.Setup(x => x.GetPorIdempotenciaAsync(_usuarioId, clave)).ReturnsAsync(p);
                return p;
            });
        var primero = await registrar.RegistrarAbonoAsync(_cobroId, Pago(), _usuarioId, clave);
        var repetido = await registrar.RegistrarAbonoAsync(_cobroId, Pago(), _usuarioId, clave);
        Assert.Equal(primero.Id, repetido.Id);
        _repositorio.Verify(x => x.RegistrarAsync(It.IsAny<Pago>(), false, _usuarioId), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Registrar_ClavesEquivalentes_PersisteUnaClaveCanonica(bool total)
    {
        var key = Guid.NewGuid();
        var canonical = key.ToString("D");
        _repositorio.Setup(x => x.RegistrarAsync(It.IsAny<Pago>(), total, _usuarioId))
            .ReturnsAsync((Pago p, bool esPagoTotal, Guid usuario) =>
            {
                Assert.Equal(canonical, p.ClaveIdempotencia);
                p.SaldoAnterior = total ? p.Monto : 500000m;
                p.SaldoPosterior = p.SaldoAnterior - p.Monto;
                p.TipoMovimiento = total ? TipoMovimientoPago.PagoTotal : TipoMovimientoPago.Abono;
                _repositorio.Setup(x => x.GetPorIdempotenciaAsync(_usuarioId, canonical)).ReturnsAsync(p);
                return p;
            });
        var service = SUT();
        Task<PagoResponseDto> Register(string value, decimal amount) => total
            ? service.RegistrarPagoTotalAsync(_cobroId, Pago(amount), _usuarioId, value)
            : service.RegistrarAbonoAsync(_cobroId, Pago(amount), _usuarioId, value);

        var first = await Register(key.ToString("N"), 200000m);
        var replay = await Register(key.ToString("B"), 200000m);
        Assert.Equal(first.Id, replay.Id);
        _repositorio.Verify(x => x.GetPorIdempotenciaAsync(_usuarioId, canonical), Times.Exactly(2));
        await Assert.ThrowsAsync<ConflictException>(() => Register(key.ToString("P"), 100000m));
        _repositorio.Verify(x => x.RegistrarAsync(It.IsAny<Pago>(), total, _usuarioId), Times.Once);
    }

    [Fact]
    public async Task ClaveReutilizadaConMontoDistinto_GeneraConflicto()
    {
        _repositorio.Setup(x => x.GetPorIdempotenciaAsync(_usuarioId, It.IsAny<string>()))
            .ReturnsAsync(new Pago { RequestHash = "DIFERENTE" });
        await Assert.ThrowsAsync<ConflictException>(() => SUT().RegistrarAbonoAsync(
            _cobroId, Pago(), _usuarioId, Guid.NewGuid().ToString()));
    }

    [Fact]
    public async Task Historial_ParametrosDePaginacionInvalidos_SeRechazan()
    {
        await Assert.ThrowsAsync<BusinessException>(() => SUT().ObtenerHistorialAsync(_cobroId, _usuarioId, 0, 50));
        await Assert.ThrowsAsync<BusinessException>(() => SUT().ObtenerHistorialAsync(_cobroId, _usuarioId, 1, 101));
    }

    [Fact]
    public async Task ObtenerSaldo_CalculaTotalPagado()
    {
        _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, CancellationToken.None))
            .ReturnsAsync(new Cobro
            {
                Id = _cobroId,
                ValorTotal = 500000m,
                SaldoPendiente = 300000m
            });
        var saldo = await SUT().ObtenerSaldoAsync(_cobroId, _usuarioId);
        Assert.Equal(200000m, saldo.TotalPagado);
        Assert.Equal(300000m, saldo.SaldoPendiente);
    }

    private PagosController ReadController(bool admin)
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, _usuarioId.ToString()) }, "Test");
        if (admin)
            identity.AddClaim(new Claim(ClaimTypes.Role, Roles.AdministradorEmpresa));
        return new PagosController(SUT())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            }
        };
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Saldo_PropagatesReadCancellation(bool admin)
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var cancellationToken = source.Token;
        if (admin)
            _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, true, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        else
            _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        var controller = ReadController(admin);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.Saldo(_cobroId, cancellationToken));
        Assert.Equal(cancellationToken, error.CancellationToken);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Movimientos_PropagatesReadCancellation(bool admin)
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var cancellationToken = source.Token;
        var request = new MovimientosListRequestDto();
        var cobro = new Cobro
        {
            Id = _cobroId,
            UsuarioId = _usuarioId
        };
        if (admin)
            _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, true, cancellationToken)).ReturnsAsync(cobro);
        else
            _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, cancellationToken)).ReturnsAsync(cobro);
        _repositorio.Setup(x => x.ObtenerHistorialAsync(_cobroId, request, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        var controller = ReadController(admin);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.Movimientos(_cobroId, request, cancellationToken));
        Assert.Equal(cancellationToken, error.CancellationToken);
        if (admin)
            _repositorio.Verify(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, true, cancellationToken), Times.Once);
        else
            _repositorio.Verify(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, cancellationToken), Times.Once);
        _repositorio.Verify(x => x.ObtenerHistorialAsync(_cobroId, request, cancellationToken), Times.Once);
    }
}
