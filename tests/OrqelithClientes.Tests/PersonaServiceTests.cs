using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using OrqelithClientes.Modules.Personas.Controllers;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Repository;
using OrqelithClientes.Modules.Personas.Services;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithClientes.Tests;

public class PersonaServiceTests
{
    private readonly Mock<IPersonaRepository> _repo = new();
    private readonly Guid _usuarioId = Guid.NewGuid();
    public PersonaServiceTests() => _repo.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);
    private PersonaService SUT() => new(_repo.Object, new AllowModuleAdmissionForTest());
    private static CreatePersonaDto Natural() => new()
    {
        TipoPersona = TipoPersona.Natural,
        TipoDocumento = "CC",
        NumeroDocumento = "123456789",
        Nombres = "Ana",
        Apellidos = "López",
        Email = "ana@test.local",
        Pais = "Colombia"
    };

    [Fact]
    public async Task CrearNatural_SinApellidos_Rechaza()
    {
        var dto = Natural();
        dto.Apellidos = "  ";
        await Assert.ThrowsAsync<BusinessException>(() => SUT().CreateAsync(dto, _usuarioId));
        _repo.Verify(x => x.AddAsync(It.IsAny<Persona>()), Times.Never);
    }

    [Fact]
    public async Task CrearJuridica_SinRazonSocial_Rechaza()
    {
        var dto = Natural();
        dto.TipoPersona = TipoPersona.Juridica;
        await Assert.ThrowsAsync<BusinessException>(() => SUT().CreateAsync(dto, _usuarioId));
    }

    [Fact]
    public async Task CrearPersona_DocumentoDuplicado_GeneraConflicto()
    {
        var dto = Natural();
        _repo.Setup(x => x.ExistsDocumentoAsync("CC", dto.NumeroDocumento, _usuarioId)).ReturnsAsync(true);
        await Assert.ThrowsAsync<ConflictException>(() => SUT().CreateAsync(dto, _usuarioId));
        _repo.Verify(x => x.AddAsync(It.IsAny<Persona>()), Times.Never);
    }

    [Fact]
    public async Task CrearPersona_Valida_GuardaYNormalizaDocumento()
    {
        var dto = Natural();
        dto.TipoDocumento = " cc ";
        dto.Nombres = " Ana ";
        var resultado = await SUT().CreateAsync(dto, _usuarioId);
        Assert.Equal("CC", resultado.TipoDocumento);
        Assert.Equal("Ana López", resultado.NombreDisplay);
        _repo.Verify(x => x.AddAsync(It.Is<Persona>(p => p.TipoDocumento == "CC")), Times.Once);
        _repo.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ConsultarPersona_Inexistente_GeneraNotFound()
    {
        var id = Guid.NewGuid();
        _repo.Setup(x => x.GetAsync(It.Is<PersonasListRequestDto>(q => q.Id == id), _usuarioId, false, false, CancellationToken.None)).ReturnsAsync(Array.Empty<Persona>());
        await Assert.ThrowsAsync<NotFoundException>(() => SUT().GetAsync(new PersonasListRequestDto { Id = id }, _usuarioId, false));
    }

    [Fact]
    public async Task ActualizarPersona_ConNombreObligatorioFaltante_Rechaza()
    {
        var actual = new Persona
        {
            Id = Guid.NewGuid(),
            PropietarioUsuarioId = _usuarioId,
            TipoPersona = TipoPersona.Natural,
            RowVersion = new byte[8],
            Nombres = "Ana",
            Apellidos = "López"
        };
        _repo.Setup(x => x.GetAsync(It.Is<PersonasListRequestDto>(q => q.Id == actual.Id), _usuarioId, false, true, CancellationToken.None)).ReturnsAsync(new[] { actual });
        var dto = new UpdatePersonaDto
        {
            RowVersion = actual.RowVersion,
            Nombres = "Ana",
            Apellidos = "",
            Email = "ana@test.local"
        };
        await Assert.ThrowsAsync<BusinessException>(() => SUT().UpdateAsync(actual.Id, dto, _usuarioId, false));
        _repo.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task ActualizarPersona_Valida_ConservaTipoDocumento()
    {
        var actual = new Persona
        {
            Id = Guid.NewGuid(),
            PropietarioUsuarioId = _usuarioId,
            TipoPersona = TipoPersona.Natural,
            RowVersion = new byte[8],
            TipoDocumento = "CC",
            NumeroDocumento = "123",
            Nombres = "Ana",
            Apellidos = "López"
        };
        _repo.Setup(x => x.GetAsync(It.Is<PersonasListRequestDto>(q => q.Id == actual.Id), _usuarioId, false, true, CancellationToken.None)).ReturnsAsync(new[] { actual });
        var dto = new UpdatePersonaDto
        {
            RowVersion = actual.RowVersion,
            Nombres = "Laura",
            Apellidos = "Pérez",
            Email = "laura@test.local"
        };
        var now = DateTimeOffset.Parse("2026-11-30T12:00:00Z");
        var service = new PersonaService(_repo.Object, new AllowModuleAdmissionForTest(), new FixedClock(now));
        var respuesta = await service.UpdateAsync(actual.Id, dto, _usuarioId, false);
        Assert.Equal<DateTimeOffset?>(now, actual.FechaActualizacionUtc);
        Assert.Equal("Laura Pérez", respuesta.NombreDisplay);
        Assert.Equal("CC", actual.TipoDocumento);
        _repo.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task NuevasAltasPausadas_NoGuarda()
    {
        var gate = new Mock<IModuleAdmission>();
        gate.Setup(x => x.RequireNewOperationAsync(BusinessModules.Clientes)).ThrowsAsync(new ConflictException("Pausado"));
        var service = new PersonaService(_repo.Object, gate.Object);
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(Natural(), _usuarioId));
        _repo.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    private PersonasController ReadController(bool admin)
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, _usuarioId.ToString()) }, "Test");
        if (admin)
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, OrqelithCommon.Constants.Roles.AdministradorEmpresa));
            identity.AddClaim(new Claim(Permissions.ClaimType, Permissions.ClientesRead));
        }
        return new PersonasController(SUT())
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
            _repo.Setup(x => x.GetAsync(It.Is<PersonasListRequestDto>(q => q.Id == id), _usuarioId, true, false, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        else
            _repo.Setup(x => x.GetAsync(It.Is<PersonasListRequestDto>(q => q.Id == id), _usuarioId, false, false, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        var controller = ReadController(admin);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.Get(new PersonasListRequestDto { Id = id }, cancellationToken));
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
        var request = new PersonasListRequestDto();
        _repo.Setup(x => x.PageAsync(request, _usuarioId, admin, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        var controller = ReadController(admin);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.List(request, cancellationToken));
        Assert.Equal(cancellationToken, error.CancellationToken);
    }
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
