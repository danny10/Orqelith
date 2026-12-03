using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Moq;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Empresas.Entities;
using OrqelithClientes.Modules.Empresas.Repository;
using OrqelithClientes.Modules.Empresas.Services;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Repository;
using OrqelithClientes.Modules.Personas.Services;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class ClientConcurrencyTests
{
    private static readonly byte[] Current = { 0, 0, 0, 0, 0, 0, 0, 1 };
    private static readonly byte[] Old = { 0, 0, 0, 0, 0, 0, 0, 2 };
    private static readonly Guid Owner = Guid.NewGuid();

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(9)]
    public async Task InvalidVersionIsRejectedBeforeMutation(int? length)
    {
        var entity = new Persona
        {
            TipoPersona = TipoPersona.Natural,
            Nombres = "Ana",
            RowVersion = Current
        };
        var repo = new Mock<IPersonaRepository>();
        repo.Setup(r => r.GetAsync(It.Is<PersonasListRequestDto>(q => q.Id == entity.Id), Owner, false, true, CancellationToken.None)).ReturnsAsync(new[] { entity });
        var dto = new UpdatePersonaDto
        {
            RowVersion = length.HasValue ? new byte[length.Value] : null,
            Nombres = "Otra",
            Apellidos = "Persona",
            Email = "demo@example.test"
        };
        Assert.False(Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true));
        await Assert.ThrowsAsync<BusinessException>(() => new PersonaService(repo.Object, new AllowModuleAdmissionForTest()).UpdateAsync(entity.Id, dto, Owner, false));
        Assert.Equal("Ana", entity.Nombres);
        repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task StalePersonIsRejectedBeforeMutation()
    {
        var entity = new Persona
        {
            TipoPersona = TipoPersona.Natural,
            Nombres = "Ana",
            RowVersion = Current
        };
        var repo = new Mock<IPersonaRepository>();
        repo.Setup(r => r.GetAsync(It.Is<PersonasListRequestDto>(q => q.Id == entity.Id), Owner, false, true, CancellationToken.None)).ReturnsAsync(new[] { entity });
        var dto = new UpdatePersonaDto
        {
            RowVersion = Old,
            Nombres = "Otra",
            Apellidos = "Persona",
            Email = "demo@example.test"
        };
        await Assert.ThrowsAsync<ConflictException>(() => new PersonaService(repo.Object, new AllowModuleAdmissionForTest()).UpdateAsync(entity.Id, dto, Owner, false));
        Assert.Equal("Ana", entity.Nombres);
        repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task SqlConcurrencyExceptionIsMappedToConflict()
    {
        var entity = new Persona
        {
            TipoPersona = TipoPersona.Natural,
            RowVersion = Current
        };
        var repo = new Mock<IPersonaRepository>();
        repo.Setup(r => r.GetAsync(It.Is<PersonasListRequestDto>(q => q.Id == entity.Id), Owner, false, true, CancellationToken.None)).ReturnsAsync(new[] { entity });
        repo.Setup(r => r.SaveChangesAsync()).ThrowsAsync(new DbUpdateConcurrencyException());
        var dto = new UpdatePersonaDto
        {
            RowVersion = Current,
            Nombres = "Ana",
            Apellidos = "Persona",
            Email = "demo@example.test"
        };
        await Assert.ThrowsAsync<ConflictException>(() => new PersonaService(repo.Object, new AllowModuleAdmissionForTest()).UpdateAsync(entity.Id, dto, Owner, false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EitherCompanyVersionCanRejectTheEntireUpdate(bool stalePerson)
    {
        var person = new Persona
        {
            TipoPersona = TipoPersona.Juridica,
            RazonSocial = "Original",
            RowVersion = Current
        };
        var company = new Empresa
        {
            PersonaId = person.Id,
            NombreComercial = "Original",
            RowVersion = Current
        };
        var repo = new Mock<IEmpresaRepository>();
        repo.Setup(r => r.GetAsync(It.Is<EmpresasListRequestDto>(q => q.Id == person.Id), Owner, false, true, CancellationToken.None)).ReturnsAsync(new[] { person });
        repo.Setup(r => r.GetDetailsAsync(It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == person.Id), Owner, false, true, CancellationToken.None)).ReturnsAsync(new[] { company });
        var dto = new ActualizarEmpresaDto
        {
            RowVersion = stalePerson ? Old : Current,
            EmpresaRowVersion = stalePerson ? Current : Old,
            RazonSocial = "Otra",
            NombreComercial = "Otra",
            Email = "demo@example.test"
        };
        await Assert.ThrowsAsync<ConflictException>(() => new EmpresaService(repo.Object, new AllowModuleAdmissionForTest()).UpdateAsync(person.Id, dto, Owner, false));
        Assert.Equal("Original", person.RazonSocial);
        Assert.Equal("Original", company.NombreComercial);
        repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public void CompanyDetailVersionMustBePresentEvenWhenNull()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ActualizarEmpresaDto>("{\"rowVersion\":\"AAAAAAAAAAE=\"}", options));
        var dto = JsonSerializer.Deserialize<ActualizarEmpresaDto>("{\"rowVersion\":\"AAAAAAAAAAE=\",\"empresaRowVersion\":null}", options);
        Assert.NotNull(dto);
        Assert.Null(dto.EmpresaRowVersion);
        Assert.Equal(Current, dto.RowVersion);
    }
}
