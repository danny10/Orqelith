using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Moq;
using OrqelithCobros.Modules.Cobros.Controllers;
using OrqelithCobros.Integrations;
using OrqelithCobros.Modules.Cobros.Dto;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Cobros.Repository;
using OrqelithCobros.Modules.Cobros.Services;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithCobros.Tests;

public class CobroServiceTests
{
    private readonly Mock<ICobroRepository> _cobros = new();
    private readonly Mock<IIdempotencyRepository> _idempotencia = new();
    private readonly Mock<IClientesApiClient> _clientes = new();
    public CobroServiceTests() => _cobros.Setup(x => x.SaveChangesAsync()).ReturnsAsync(2);
    private CobroService SUT() => new(_cobros.Object, _idempotencia.Object, _clientes.Object, new AllowModuleAdmissionForTest());
    private readonly Guid _usuario = Guid.NewGuid();
    private static CreateCobroDto CobroValido(Guid personaId) => new()
    {
        PersonaId = personaId,
        TipoCobro = TipoCobro.Individual,
        Descripcion = "Servicio de desarrollo",
        ValorTotal = 500000m,
        Moneda = "COP",
        FechaVencimiento = new DateOnly(2027, 1, 31)
    };
    private void ClienteActivo(Guid id, TipoPersona tipo = TipoPersona.Natural, bool activo = true) =>
        _clientes.Setup(c => c.GetPersonaAsync(id)).ReturnsAsync(new PersonaSummaryDto
        {
            Id = id,
            TipoPersona = tipo,
            Activo = activo,
            NombreDisplay = "Cliente Demo"
        });

    [Theory]
    [InlineData("0")]
    [InlineData("-50")]
    [InlineData("10.999")]
    [InlineData("10000000000000000")]
    public async Task CrearCobro_MontoInvalido_Rechaza(string valor)
    {
        var dto = CobroValido(Guid.NewGuid());
        dto.ValorTotal = decimal.Parse(valor, CultureInfo.InvariantCulture);
        await Assert.ThrowsAsync<BusinessException>(() => SUT().CreateAsync(dto, _usuario, Guid.NewGuid().ToString()));
        _clientes.Verify(c => c.GetPersonaAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task CrearCobro_ClaveIdempotenciaInvalida_Rechaza()
    {
        await Assert.ThrowsAsync<BusinessException>(() => SUT().CreateAsync(
            CobroValido(Guid.NewGuid()), _usuario, "clave-no-guid"));
    }

    [Fact]
    public async Task CrearCobro_ClienteInactivo_Rechaza()
    {
        var clienteId = Guid.NewGuid();
        ClienteActivo(clienteId, activo: false);
        await Assert.ThrowsAsync<BusinessException>(() => SUT().CreateAsync(
            CobroValido(clienteId), _usuario, Guid.NewGuid().ToString()));
        _cobros.Verify(c => c.AddAsync(It.IsAny<Cobro>()), Times.Never);
    }

    [Fact]
    public async Task CrearCobro_TipoDistintoAlCliente_Rechaza()
    {
        var clienteId = Guid.NewGuid();
        ClienteActivo(clienteId, TipoPersona.Juridica);
        await Assert.ThrowsAsync<BusinessException>(() => SUT().CreateAsync(
            CobroValido(clienteId), _usuario, Guid.NewGuid().ToString()));
    }

    [Fact]
    public async Task CrearCobro_Valido_IniciaPendienteConSaldoIgualAlValor()
    {
        var id = Guid.NewGuid();
        ClienteActivo(id);
        var respuesta = await SUT().CreateAsync(CobroValido(id), _usuario, Guid.NewGuid().ToString());
        Assert.Equal(500000m, respuesta.SaldoPendiente);
        Assert.Equal(EstadoCobro.Pendiente, respuesta.Estado);
        _cobros.Verify(c => c.AddAsync(It.Is<Cobro>(c => c.SaldoPendiente == 500000m)), Times.Once);
        _idempotencia.Verify(c => c.AddAsync(It.IsAny<IdempotencyRecord>()), Times.Once);
        _cobros.Verify(c => c.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CrearCobro_NombreClienteDe241Caracteres_ConservaNombreCompleto()
    {
        var id = Guid.NewGuid();
        var nombre = new string('A', 120) + " " + new string('B', 120);
        _clientes.Setup(c => c.GetPersonaAsync(id)).ReturnsAsync(new PersonaSummaryDto
        {
            Id = id,
            TipoPersona = TipoPersona.Natural,
            Activo = true,
            NombreDisplay = nombre
        });

        var respuesta = await SUT().CreateAsync(CobroValido(id), _usuario, Guid.NewGuid().ToString());

        Assert.Equal(nombre, respuesta.NombreCliente);
        _cobros.Verify(c => c.AddAsync(It.Is<Cobro>(x => x.NombreCliente == nombre)), Times.Once);
        _cobros.Verify(c => c.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CrearCobro_ClavesEquivalentes_PersisteUnaClaveCanonica()
    {
        var id = Guid.NewGuid();
        ClienteActivo(id);
        var dto = CobroValido(id);
        var key = Guid.NewGuid();
        var canonical = key.ToString("D");
        _idempotencia.Setup(x => x.AddAsync(It.IsAny<IdempotencyRecord>()))
            .Callback<IdempotencyRecord>(record =>
            {
                Assert.Equal(canonical, record.Clave);
                _idempotencia.Setup(x => x.GetAsync(_usuario, canonical)).ReturnsAsync(record);
            }).Returns(Task.CompletedTask);

        var service = SUT();
        var first = await service.CreateAsync(dto, _usuario, key.ToString("N"));
        var replay = await service.CreateAsync(dto, _usuario, key.ToString("B"));
        Assert.Equal(first.Id, replay.Id);
        _idempotencia.Verify(x => x.GetAsync(_usuario, canonical), Times.Exactly(2));
        _idempotencia.Verify(x => x.AddAsync(It.IsAny<IdempotencyRecord>()), Times.Once);
        _cobros.Verify(x => x.SaveChangesAsync(), Times.Once);

        dto.ValorTotal += 1m;
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(dto, _usuario, key.ToString("P")));
        _cobros.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CrearCobro_MismaClaveYMismoContenido_DevuelveExistenteSinGuardar()
    {
        var id = Guid.NewGuid();
        var dto = CobroValido(id);
        var clave = Guid.NewGuid().ToString();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(dto))));
        var existente = new Cobro
        {
            Id = Guid.NewGuid(),
            PersonaId = id,
            UsuarioId = _usuario,
            ValorTotal = 500000m,
            SaldoPendiente = 500000m,
            Estado = EstadoCobro.Pendiente
        };
        _idempotencia.Setup(x => x.GetAsync(_usuario, clave))
            .ReturnsAsync(new IdempotencyRecord
            {
                RequestHash = hash,
                Cobro = existente
            });
        var gate = new Mock<IModuleAdmission>(MockBehavior.Strict);
        var respuesta = await new CobroService(_cobros.Object, _idempotencia.Object, _clientes.Object, gate.Object)
            .CreateAsync(dto, _usuario, clave);
        gate.VerifyNoOtherCalls();
        Assert.Equal(existente.Id, respuesta.Id);
        _clientes.Verify(x => x.GetPersonaAsync(It.IsAny<Guid>()), Times.Never);
        _cobros.Verify(x => x.AddAsync(It.IsAny<Cobro>()), Times.Never);
    }

    [Theory]
    [InlineData("10", "10.00")]
    [InlineData("10.00", "10")]
    [InlineData("10.50", "10.5000")]
    [InlineData("0.0100000000000000000000000000", "0.01")]
    [InlineData("9999999999999999.99", "9999999999999999.990")]
    public async Task CrearCobro_ReplayHistorico_AceptaSoloEscalaDecimalEquivalente(string original, string retry)
    {
        var dto = CobroValido(Guid.NewGuid());
        dto.ValorTotal = decimal.Parse(original, CultureInfo.InvariantCulture);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(dto))));
        var key = Guid.NewGuid().ToString();
        var cobro = new Cobro
        {
            Id = Guid.NewGuid(),
            PersonaId = dto.PersonaId,
            UsuarioId = _usuario,
            ValorTotal = dto.ValorTotal,
            SaldoPendiente = dto.ValorTotal,
            Estado = EstadoCobro.Pendiente
        };
        _idempotencia.Setup(x => x.GetAsync(_usuario, key)).ReturnsAsync(new IdempotencyRecord { RequestHash = hash, Cobro = cobro });
        dto.ValorTotal = decimal.Parse(retry, CultureInfo.InvariantCulture);
        var service = SUT();
        Assert.Equal(cobro.Id, (await service.CreateAsync(dto, _usuario, key)).Id);
        dto.Descripcion += " distinto";
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(dto, _usuario, key));
        _cobros.Verify(x => x.SaveChangesAsync(), Times.Never);
        _clientes.Verify(x => x.GetPersonaAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task CrearCobro_ReplayNuevo_EscalaEquivalenteNoCreaOtroCobro()
    {
        var dto = CobroValido(Guid.NewGuid());
        dto.ValorTotal = 10m;
        ClienteActivo(dto.PersonaId);
        var key = Guid.NewGuid().ToString();
        IdempotencyRecord? saved = null;
        _idempotencia.Setup(x => x.GetAsync(_usuario, key)).ReturnsAsync(() => saved);
        _idempotencia.Setup(x => x.AddAsync(It.IsAny<IdempotencyRecord>())).Callback<IdempotencyRecord>(record => saved = record).Returns(Task.CompletedTask);
        var service = SUT();
        var first = await service.CreateAsync(dto, _usuario, key);
        Assert.NotNull(saved);
        Assert.Equal(0, (decimal.GetBits(dto.ValorTotal)[3] >> 16) & 0xff);
        dto.ValorTotal = 10.00m;
        Assert.Equal(first.Id, (await service.CreateAsync(dto, _usuario, key)).Id);
        dto.ValorTotal = 10.01m;
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(dto, _usuario, key));
        _cobros.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CrearCobro_ReutilizarClaveConOtroContenido_GeneraConflicto()
    {
        var id = Guid.NewGuid();
        var clave = Guid.NewGuid().ToString();
        _idempotencia.Setup(x => x.GetAsync(_usuario, clave))
            .ReturnsAsync(new IdempotencyRecord
            {
                RequestHash = "OTRO_HASH",
                Cobro = new Cobro()
            });
        await Assert.ThrowsAsync<ConflictException>(() => SUT().CreateAsync(CobroValido(id), _usuario, clave));
    }

    [Fact]
    public async Task ConsultarCobroAjeno_NoDevuelveDatos()
    {
        var id = Guid.NewGuid();
        _cobros.Setup(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.Id == id), _usuario, false, CancellationToken.None)).ReturnsAsync(Array.Empty<Cobro>());
        await Assert.ThrowsAsync<NotFoundException>(() => SUT().GetAsync(new CobrosListRequestDto { Id = id }, _usuario, false));
    }

    [Fact]
    public async Task ListarCobros_SeFiltraPorUsuarioEnRepositorio()
    {
        var personaId = Guid.NewGuid();
        _cobros.Setup(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.PersonaId == personaId), _usuario, false, CancellationToken.None))
            .ReturnsAsync(Array.Empty<Cobro>());
        var resultado = await SUT().GetAsync(new CobrosListRequestDto { PersonaId = personaId }, _usuario, false);
        Assert.Empty(resultado);
        _cobros.Verify(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.PersonaId == personaId), _usuario, false, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task EditarCobroAjeno_NoPermiteModificar()
    {
        var id = Guid.NewGuid();
        _cobros.Setup(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.Id == id), _usuario, false, CancellationToken.None)).ReturnsAsync(Array.Empty<Cobro>());
        await Assert.ThrowsAsync<NotFoundException>(() => SUT().UpdateAsync(id,
            new UpdateCobroDto
            {
                RowVersion = new byte[8],
                Descripcion = "Prueba",
                FechaVencimiento = new DateOnly(2027, 1, 31)
            },
            _usuario, false));
        _cobros.Verify(x => x.TryUpdatePendienteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<DateOnly>(), It.IsAny<DateTimeOffset>(), false), Times.Never);
    }

    [Fact]
    public async Task ActualizarCobroParcial_RechazaCambios()
    {
        var id = Guid.NewGuid();
        _cobros.Setup(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.Id == id), _usuario, false, CancellationToken.None)).ReturnsAsync(new Cobro[] { new Cobro {
            Id = id,
            UsuarioId = _usuario,
            Estado = EstadoCobro.Parcial,
            RowVersion = new byte[8]
        } });
        await Assert.ThrowsAsync<ConflictException>(() => SUT().UpdateAsync(id,
            new UpdateCobroDto
            {
                RowVersion = new byte[8],
                Descripcion = "Cambio",
                FechaVencimiento = new DateOnly(2027, 1, 31)
            }, _usuario, false));
        _cobros.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task NuevasAltasPausadas_NoCreaCobroNiConsultaCliente()
    {
        var gate = new Mock<IModuleAdmission>();
        gate.Setup(x => x.RequireNewOperationAsync(BusinessModules.Cobros)).ThrowsAsync(new ConflictException("Pausado"));
        var service = new CobroService(_cobros.Object, _idempotencia.Object, _clientes.Object, gate.Object);
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(CobroValido(Guid.NewGuid()), _usuario, Guid.NewGuid().ToString()));
        _clientes.Verify(x => x.GetPersonaAsync(It.IsAny<Guid>()), Times.Never);
        _cobros.Verify(x => x.SaveChangesAsync(), Times.Never);
        _idempotencia.Verify(x => x.AddAsync(It.IsAny<IdempotencyRecord>()), Times.Never);
    }

    private CobrosController ReadController(bool admin)
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, _usuario.ToString()) }, "Test");
        if (admin)
            identity.AddClaim(new Claim(ClaimTypes.Role, Roles.AdministradorEmpresa));
        return new CobrosController(SUT())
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
    public async Task GetById_PropagatesReadCancellation(bool admin)
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var cancellationToken = source.Token;
        var id = Guid.NewGuid();
        if (admin)
            _cobros.Setup(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.Id == id), _usuario, true, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        else
            _cobros.Setup(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.Id == id), _usuario, false, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        var controller = ReadController(admin);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.Get(new CobrosListRequestDto { Id = id }, cancellationToken));
        Assert.Equal(cancellationToken, error.CancellationToken);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task List_PropagatesReadCancellation(bool admin)
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var cancellationToken = source.Token;
        var request = new CobrosListRequestDto();
        _cobros.Setup(x => x.PageAsync(request, _usuario, admin, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        var controller = ReadController(admin);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.List(request, cancellationToken));
        Assert.Equal(cancellationToken, error.CancellationToken);
    }
}
