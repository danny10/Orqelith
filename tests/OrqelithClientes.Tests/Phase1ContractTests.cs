using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Mapper;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class Phase1ContractTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public void PatchClearsExplicitNullButPreservesOmittedFields()
    {
        var dto = JsonSerializer.Deserialize<UpdatePersonaDto>(
            """{"rowVersion":"AAAAAAAAAAE=","telefono":null}""", Json)!;
        var person = new Persona { Nombres = "Ana", Email = "ana@example.test", Telefono = "3001234567", Activo = true };
        Assert.True(dto.Has(nameof(dto.Telefono)));
        Assert.False(dto.Has(nameof(dto.Email)));
        Assert.True(Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true));
        PersonaMapper.ApplyPatch(person, dto);
        Assert.Null(person.Telefono);
        Assert.Equal("Ana", person.Nombres);
        Assert.Equal("ana@example.test", person.Email);
        Assert.True(person.Activo);
    }

    [Theory]
    [InlineData("""{"rowVersion":"AAAAAAAAAAE=","email":null}""")]
    [InlineData("""{"rowVersion":"AAAAAAAAAAE="}""")]
    public void PatchRejectsInvalidOrEmptyChanges(string json)
    {
        var dto = JsonSerializer.Deserialize<UpdatePersonaDto>(json, Json)!;
        Assert.False(Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true));
    }

    [Theory]
    [InlineData("""{"rowVersion":"AAAAAAAAAAE=","organizacionId":"00000000-0000-0000-0000-000000000001"}""")]
    [InlineData("""{"telefono":"3001234567"}""")]
    public void PatchRejectsUnknownFieldsOrMissingVersion(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<UpdatePersonaDto>(json, Json));
}
