using Moq;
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
        await Assert.ThrowsAsync<NotFoundException>(() => SUT().GetByIdAsync(Guid.NewGuid(), _usuarioId));
    }

    [Fact]
    public async Task ConsultarEmpresaJuridicaAntigua_SinDetalle_SeMantieneVisible()
    {
        var id = Guid.NewGuid();
        _repo.Setup(x => x.GetPersonaJuridicaAsync(id, _usuarioId)).ReturnsAsync(new Persona
        {
            Id = id,
            PropietarioUsuarioId = _usuarioId,
            TipoPersona = TipoPersona.Juridica,
            RazonSocial = "Existente SAS"
        });
        var resultado = await SUT().GetByIdAsync(id, _usuarioId);
        Assert.Equal(id, resultado.Id);
        Assert.Equal("Existente SAS", resultado.RazonSocial);
    }

    [Fact]
    public async Task ActualizarEmpresaAnterior_SinDetalle_CreaElDetalle()
    {
        var id = Guid.NewGuid();
        _repo.Setup(x => x.GetPersonaJuridicaAsync(id, _usuarioId)).ReturnsAsync(new Persona
        {
            Id = id,
            PropietarioUsuarioId = _usuarioId,
            TipoPersona = TipoPersona.Juridica,
            RazonSocial = "Anterior SAS"
        });
        var dto = new ActualizarEmpresaDto
        {
            RazonSocial = "Actualizada SAS",
            Email = "nueva@test.local",
            Pais = "Colombia",
            NombreComercial = "Actualizada"
        };
        var respuesta = await SUT().UpdateAsync(id, dto, _usuarioId);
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
}
