using Moq;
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
        _repo.Setup(x => x.GetByDocumentoAsync("CC", dto.NumeroDocumento, _usuarioId))
            .ReturnsAsync(new Persona { Id = Guid.NewGuid() });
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
        await Assert.ThrowsAsync<NotFoundException>(() => SUT().GetByIdAsync(Guid.NewGuid(), _usuarioId));
    }

    [Fact]
    public async Task ActualizarPersona_ConNombreObligatorioFaltante_Rechaza()
    {
        var actual = new Persona
        {
            Id = Guid.NewGuid(),
            PropietarioUsuarioId = _usuarioId,
            TipoPersona = TipoPersona.Natural,
            Nombres = "Ana",
            Apellidos = "López"
        };
        _repo.Setup(x => x.GetByIdAsync(actual.Id, _usuarioId)).ReturnsAsync(actual);
        var dto = new UpdatePersonaDto
        {
            Nombres = "Ana",
            Apellidos = "",
            Email = "ana@test.local"
        };
        await Assert.ThrowsAsync<BusinessException>(() => SUT().UpdateAsync(actual.Id, dto, _usuarioId));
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
            TipoDocumento = "CC",
            NumeroDocumento = "123",
            Nombres = "Ana",
            Apellidos = "López"
        };
        _repo.Setup(x => x.GetByIdAsync(actual.Id, _usuarioId)).ReturnsAsync(actual);
        var dto = new UpdatePersonaDto
        {
            Nombres = "Laura",
            Apellidos = "Pérez",
            Email = "laura@test.local"
        };
        var respuesta = await SUT().UpdateAsync(actual.Id, dto, _usuarioId);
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
}
