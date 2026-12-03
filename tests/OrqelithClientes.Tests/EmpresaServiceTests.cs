using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using OrqelithClientes.Modules.Empresas.Controllers;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Empresas.Entities;
using OrqelithClientes.Modules.Empresas.Repository;
using OrqelithClientes.Modules.Empresas.Services;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithClientes.Tests;

public class EmpresaServiceTests
{
    private readonly Mock<IEmpresaRepository> _repo = new();
    private readonly Guid _usuarioId = Guid.NewGuid();
    public EmpresaServiceTests()
    {
        _repo.Setup(x => x.SaveChangesAsync()).ReturnsAsync(2);
        _repo.Setup(x => x.GetDetailsAsync(It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Empresa>());
    }
    private EmpresaService SUT() => new(_repo.Object, new AllowModuleAdmissionForTest());
    private static CrearEmpresaDto EmpresaValida() => new()
    {
        TipoDocumento = "NIT",
        NumeroDocumento = "901123456",
        RazonSocial = "Empresa Demo SAS",
        Email = "contacto@test.local",
        Pais = "Colombia",
        NombreComercial = "Demo"
    };

    [Fact]
    public async Task CrearEmpresa_SinRazonSocial_Rechaza()
    {
        var dto = EmpresaValida();
        dto.RazonSocial = " ";
        await Assert.ThrowsAsync<BusinessException>(() => SUT().CreateAsync(dto, _usuarioId));
        _repo.Verify(x => x.AddEmpresaNueva(It.IsAny<Persona>(), It.IsAny<Empresa>()), Times.Never);
    }

    [Fact]
    public async Task CrearEmpresa_ConNITDuplicado_Rechaza()
    {
        var dto = EmpresaValida();
        _repo.Setup(x => x.ExistsDocumentoAsync("NIT", dto.NumeroDocumento, _usuarioId)).ReturnsAsync(true);
        await Assert.ThrowsAsync<ConflictException>(() => SUT().CreateAsync(dto, _usuarioId));
        _repo.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task CrearEmpresa_Valida_GuardaPersonaJuridicaYDetalle()
    {
        var resultado = await SUT().CreateAsync(EmpresaValida(), _usuarioId);
        Assert.Equal(TipoPersona.Juridica, resultado.TipoPersona);
        Assert.Equal("Empresa Demo SAS", resultado.RazonSocial);
        _repo.Verify(x => x.AddEmpresaNueva(
            It.Is<Persona>(p => p.TipoPersona == TipoPersona.Juridica),
            It.Is<Empresa>(e => e.NombreComercial == "Demo")), Times.Once);
        _repo.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ConsultarEmpresa_SinPersonaJuridica_NotFound()
    {
        var id = Guid.NewGuid();
        _repo.Setup(x => x.GetAsync(It.Is<EmpresasListRequestDto>(q => q.Id == id), _usuarioId, false, false, CancellationToken.None)).ReturnsAsync(Array.Empty<Persona>());
        await Assert.ThrowsAsync<NotFoundException>(() => SUT().GetAsync(new EmpresasListRequestDto { Id = id }, _usuarioId, false));
    }

    [Fact]
    public async Task ConsultarEmpresaJuridicaAntigua_SinDetalle_SeMantieneVisible()
    {
        var id = Guid.NewGuid();
        _repo.Setup(x => x.GetAsync(It.Is<EmpresasListRequestDto>(q => q.Id == id), _usuarioId, false, false, CancellationToken.None)).ReturnsAsync(new Persona[] { new Persona {
            Id = id,
            PropietarioUsuarioId = _usuarioId,
            TipoPersona = TipoPersona.Juridica,
            RazonSocial = "Existente SAS"
        } });
        var resultado = (await SUT().GetAsync(new EmpresasListRequestDto { Id = id }, _usuarioId, false)).Single();
        Assert.Equal(id, resultado.Id);
        Assert.Equal("Existente SAS", resultado.RazonSocial);
    }

    [Fact]
    public async Task ActualizarEmpresaAnterior_SinDetalle_CreaElDetalle()
    {
        var id = Guid.NewGuid();
        _repo.Setup(x => x.GetAsync(It.Is<EmpresasListRequestDto>(q => q.Id == id), _usuarioId, false, true, CancellationToken.None)).ReturnsAsync(new Persona[] { new Persona {
            Id = id,
            PropietarioUsuarioId = _usuarioId,
            TipoPersona = TipoPersona.Juridica,
            RowVersion = new byte[8],
            RazonSocial = "Anterior SAS"
        } });
        var dto = new ActualizarEmpresaDto
        {
            RowVersion = new byte[8],
            EmpresaRowVersion = null,
            RazonSocial = "Actualizada SAS",
            Email = "nueva@test.local",
            Pais = "Colombia",
            NombreComercial = "Actualizada"
        };
        var respuesta = await SUT().UpdateAsync(id, dto, _usuarioId, false);
        Assert.Equal("Actualizada SAS", respuesta.RazonSocial);
        _repo.Verify(x => x.AddDetalle(It.Is<Empresa>(e => e.PersonaId == id)), Times.Once);
        _repo.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task NuevasAltasPausadas_NoGuarda()
    {
        var gate = new Mock<IModuleAdmission>();
        gate.Setup(x => x.RequireNewOperationAsync(BusinessModules.Clientes)).ThrowsAsync(new ConflictException("Pausado"));
        var service = new EmpresaService(_repo.Object, gate.Object);
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(EmpresaValida(), _usuarioId));
        _repo.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    private EmpresasController ReadController(bool admin)
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, _usuarioId.ToString()) }, "Test");
        if (admin)
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, OrqelithCommon.Constants.Roles.AdministradorEmpresa));
            identity.AddClaim(new Claim(Permissions.ClaimType, Permissions.ClientesRead));
        }
        return new EmpresasController(SUT())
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
            _repo.Setup(x => x.GetAsync(It.Is<EmpresasListRequestDto>(q => q.Id == id), _usuarioId, true, false, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        else
            _repo.Setup(x => x.GetAsync(It.Is<EmpresasListRequestDto>(q => q.Id == id), _usuarioId, false, false, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        var controller = ReadController(admin);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.Get(new EmpresasListRequestDto { Id = id }, cancellationToken));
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
        var request = new EmpresasListRequestDto();
        _repo.Setup(x => x.PageAsync(request, _usuarioId, admin, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        var controller = ReadController(admin);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.List(request, cancellationToken));
        Assert.Equal(cancellationToken, error.CancellationToken);
    }

    [Fact]
    public async Task Page_PropagatesCancellationToCompanyDetails()
    {
        using var source = new CancellationTokenSource();
        var cancellationToken = source.Token;
        var request = new EmpresasListRequestDto();
        var persona = new Persona
        {
            Id = Guid.NewGuid()
        };
        _repo.Setup(x => x.PageAsync(request, _usuarioId, true, cancellationToken))
            .ReturnsAsync((1, (IReadOnlyList<Persona>)new[] { persona }));
        _repo.Setup(x => x.GetDetailsAsync(It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == persona.Id), _usuarioId, true, false, cancellationToken))
            .ThrowsAsync(new OperationCanceledException(cancellationToken));
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadController(true).List(request, cancellationToken));
        Assert.Equal(cancellationToken, error.CancellationToken);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetById_PropagatesCancellationToCompanyDetails(bool admin)
    {
        using var source = new CancellationTokenSource();
        var cancellationToken = source.Token;
        var id = Guid.NewGuid();
        var persona = new Persona
        {
            Id = id
        };
        if (admin)
        {
            _repo.Setup(x => x.GetAsync(It.Is<EmpresasListRequestDto>(q => q.Id == id), _usuarioId, true, false, cancellationToken)).ReturnsAsync(new[] { persona });
            _repo.Setup(x => x.GetDetailsAsync(It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == id), _usuarioId, true, false, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        }
        else
        {
            _repo.Setup(x => x.GetAsync(It.Is<EmpresasListRequestDto>(q => q.Id == id), _usuarioId, false, false, cancellationToken)).ReturnsAsync(new[] { persona });
            _repo.Setup(x => x.GetDetailsAsync(It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == id), _usuarioId, false, false, cancellationToken)).ThrowsAsync(new OperationCanceledException(cancellationToken));
        }
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadController(admin).Get(new EmpresasListRequestDto { Id = id }, cancellationToken));
        Assert.Equal(cancellationToken, error.CancellationToken);
    }
}
