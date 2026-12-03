using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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
    [InlineData("10000000000000000")]
    public async Task RegistrarAbono_MontoInvalido_Rechaza(string monto)
    {
        await Assert.ThrowsAsync<BusinessException>(() => SUT().RegistrarAsync(
            _cobroId, Pago(decimal.Parse(monto, CultureInfo.InvariantCulture)), _usuarioId, Guid.NewGuid().ToString(), false, false));
        _repositorio.Verify(x => x.RegistrarAsync(It.IsAny<Pago>(), It.IsAny<bool>(), It.IsAny<Guid>(), false), Times.Never);
    }

    [Fact]
    public async Task RegistrarPago_ClaveIdempotenciaNoGuid_Rechaza()
    {
        await Assert.ThrowsAsync<BusinessException>(() => SUT().RegistrarAsync(
            _cobroId, Pago(), _usuarioId, "no-uuid", true, false));
    }

    [Fact]
    public async Task RegistrarAbono_Valido_InvocaRepositorioConDatosNormalizados()
    {
        _repositorio.Setup(x => x.RegistrarAsync(It.IsAny<Pago>(), false, _usuarioId, false))
            .ReturnsAsync((Pago p, bool esPagoTotal, Guid usuario, bool admin) =>
            {
                p.SaldoAnterior = 500000m;
                p.SaldoPosterior = 300000m;
                p.TipoMovimiento = TipoMovimientoPago.Abono;
                return p;
            });
        var respuesta = await SUT().RegistrarAsync(_cobroId, Pago(), _usuarioId, Guid.NewGuid().ToString(), false, false);
        Assert.Equal(200000m, respuesta.Monto);
        Assert.Equal(300000m, respuesta.SaldoPosterior);
        _repositorio.Verify(x => x.RegistrarAsync(It.Is<Pago>(p => p.MetodoPago == "TRANSFERENCIA" &&
            p.Referencia == "banco" && p.Observacion == "prueba"), false, _usuarioId, false), Times.Once);
    }

    [Fact]
    public async Task RegistrarPagoTotal_EnviaModoPagoTotalAlRepositorio()
    {
        _repositorio.Setup(x => x.RegistrarAsync(It.IsAny<Pago>(), true, _usuarioId, false))
            .ReturnsAsync((Pago p, bool esPagoTotal, Guid usuario, bool admin) =>
            {
                p.SaldoAnterior = 300000m;
                p.SaldoPosterior = 0;
                p.TipoMovimiento = TipoMovimientoPago.PagoTotal;
                return p;
            });
        var respuesta = await SUT().RegistrarAsync(_cobroId, Pago(300000m), _usuarioId, Guid.NewGuid().ToString(), true, false);
        Assert.Equal(0, respuesta.SaldoPosterior);
        Assert.Equal(EstadoCobro.Pagado, respuesta.EstadoCobro);
    }

    [Fact]
    public async Task HistoricalFingerprint_ReplaysWithoutWritingAnotherPayment()
    {
        var key = Guid.NewGuid().ToString("D");
        var dto = new RegistrarPagoDto { Monto = 12.30m, MetodoPago = " transferencia ", Referencia = " café ", Observacion = "  " };
        var legacyPayload = JsonSerializer.Serialize(new
        {
            CobroId = _cobroId,
            Tipo = "ABONO",
            Monto = "12.30",
            Metodo = "TRANSFERENCIA",
            Referencia = "café",
            Observacion = (string?)null
        });
        var original = new Pago
        {
            CobroId = _cobroId,
            UsuarioId = _usuarioId,
            Monto = 12.30m,
            SaldoAnterior = 20m,
            SaldoPosterior = 7.70m,
            TipoMovimiento = TipoMovimientoPago.Abono,
            RequestHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(legacyPayload))),
            ClaveIdempotencia = key
        };
        _repositorio.Setup(x => x.GetPorIdempotenciaAsync(_usuarioId, key)).ReturnsAsync(original);
        _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, false, CancellationToken.None))
            .ReturnsAsync(new Cobro { Id = _cobroId, UsuarioId = _usuarioId });
        var response = await SUT().RegistrarAsync(_cobroId, dto, _usuarioId, key, false, false);
        Assert.Equal(original.Id, response.Id);
        _repositorio.Verify(x => x.RegistrarAsync(It.IsAny<Pago>(), It.IsAny<bool>(), It.IsAny<Guid>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public async Task MismaClave_MismaSolicitud_RetornaMovimientoSinDuplicarlo()
    {
        var clave = Guid.NewGuid().ToString();
        var registrar = SUT();
        _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, false, CancellationToken.None))
            .ReturnsAsync(new Cobro { Id = _cobroId, UsuarioId = _usuarioId });
        _repositorio.Setup(x => x.RegistrarAsync(It.IsAny<Pago>(), false, _usuarioId, false))
            .ReturnsAsync((Pago p, bool esPagoTotal, Guid usuario, bool admin) =>
            {
                p.SaldoAnterior = 500000m;
                p.SaldoPosterior = 300000m;
                p.TipoMovimiento = TipoMovimientoPago.Abono;
                _repositorio.Setup(x => x.GetPorIdempotenciaAsync(_usuarioId, clave)).ReturnsAsync(p);
                return p;
            });
        var primero = await registrar.RegistrarAsync(_cobroId, Pago(), _usuarioId, clave, false, false);
        var repetido = await registrar.RegistrarAsync(_cobroId, Pago(), _usuarioId, clave, false, false);
        Assert.Equal(primero.Id, repetido.Id);
        _repositorio.Verify(x => x.RegistrarAsync(It.IsAny<Pago>(), false, _usuarioId, false), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Registrar_ClavesEquivalentes_PersisteUnaClaveCanonica(bool total)
    {
        var key = Guid.NewGuid();
        var canonical = key.ToString("D");
        _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, false, CancellationToken.None))
            .ReturnsAsync(new Cobro { Id = _cobroId, UsuarioId = _usuarioId });
        _repositorio.Setup(x => x.RegistrarAsync(It.IsAny<Pago>(), total, _usuarioId, false))
            .ReturnsAsync((Pago p, bool esPagoTotal, Guid usuario, bool admin) =>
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
            ? service.RegistrarAsync(_cobroId, Pago(amount), _usuarioId, value, true, false)
            : service.RegistrarAsync(_cobroId, Pago(amount), _usuarioId, value, false, false);

        var first = await Register(key.ToString("N"), 200000m);
        var replay = await Register(key.ToString("B"), 200000m);
        Assert.Equal(first.Id, replay.Id);
        _repositorio.Verify(x => x.GetPorIdempotenciaAsync(_usuarioId, canonical), Times.Exactly(2));
        await Assert.ThrowsAsync<ConflictException>(() => Register(key.ToString("P"), 100000m));
        _repositorio.Verify(x => x.RegistrarAsync(It.IsAny<Pago>(), total, _usuarioId, false), Times.Once);
    }

    [Fact]
    public async Task ReplayAfterAdministratorRoleLoss_DoesNotExposePayment()
    {
        var key = Guid.NewGuid().ToString("D");
        _repositorio.Setup(x => x.RegistrarAsync(It.IsAny<Pago>(), false, _usuarioId, true))
            .ReturnsAsync((Pago p, bool total, Guid actor, bool admin) =>
            {
                _repositorio.Setup(x => x.GetPorIdempotenciaAsync(_usuarioId, key)).ReturnsAsync(p);
                return p;
            });
        _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, false, CancellationToken.None))
            .ThrowsAsync(new NotFoundException("Cobro no encontrado."));
        var service = SUT();
        await service.RegistrarAsync(_cobroId, Pago(), _usuarioId, key, false, true);
        await Assert.ThrowsAsync<NotFoundException>(() => service.RegistrarAsync(_cobroId, Pago(), _usuarioId, key, false, false));
        _repositorio.Verify(x => x.RegistrarAsync(It.IsAny<Pago>(), false, _usuarioId, false), Times.Never);
    }

    [Fact]
    public async Task ClaveReutilizadaConMontoDistinto_GeneraConflicto()
    {
        _repositorio.Setup(x => x.GetPorIdempotenciaAsync(_usuarioId, It.IsAny<string>()))
            .ReturnsAsync(new Pago { RequestHash = "DIFERENTE" });
        await Assert.ThrowsAsync<ConflictException>(() => SUT().RegistrarAsync(
            _cobroId, Pago(), _usuarioId, Guid.NewGuid().ToString(), false, false));
    }

    [Fact]
    public async Task Historial_ParametrosDePaginacionInvalidos_SeRechazan()
    {
        await Assert.ThrowsAsync<BusinessException>(() => SUT().ObtenerHistorialAsync(_cobroId, _usuarioId, new MovimientosListRequestDto { Pagina = 0, TamanoPagina = 50 }, false));
        await Assert.ThrowsAsync<BusinessException>(() => SUT().ObtenerHistorialAsync(_cobroId, _usuarioId, new MovimientosListRequestDto { Pagina = 1, TamanoPagina = 101 }, false));
    }

    [Fact]
    public async Task ObtenerSaldo_CalculaTotalPagado()
    {
        _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, false, CancellationToken.None))
            .ReturnsAsync(new Cobro
            {
                Id = _cobroId,
                ValorTotal = 500000m,
                SaldoPendiente = 300000m
            });
        var saldo = await SUT().ObtenerSaldoAsync(_cobroId, _usuarioId, false);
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
            _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, false, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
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
            _repositorio.Setup(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, false, cancellationToken)).ReturnsAsync(cobro);
        _repositorio.Setup(x => x.ObtenerHistorialAsync(_cobroId, request, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        var controller = ReadController(admin);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.Movimientos(_cobroId, request, cancellationToken));
        Assert.Equal(cancellationToken, error.CancellationToken);
        if (admin)
            _repositorio.Verify(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, true, cancellationToken), Times.Once);
        else
            _repositorio.Verify(x => x.ObtenerCobroAutorizadoAsync(_cobroId, _usuarioId, false, cancellationToken), Times.Once);
        _repositorio.Verify(x => x.ObtenerHistorialAsync(_cobroId, request, cancellationToken), Times.Once);
    }
}
