using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Empresas.Mapper;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Mapper;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class DocumentIdentityTests
{
    [Theory]
    [InlineData(" 00123 ", "00123")]
    [InlineData(" 001.23-4 ", "001.23-4")]
    [InlineData(" ab 12 ", "ab 12")]
    public void BothCreationPathsUseSameOpaqueDocumentRule(string input, string expected)
    {
        var person = PersonaMapper.ToEntity(new CreatePersonaDto { TipoDocumento = " cc ", NumeroDocumento = input });
        var (company, _) = EmpresaMapper.ToEntities(new CrearEmpresaDto { TipoDocumento = " cc ", NumeroDocumento = input });
        Assert.Equal("CC", person.TipoDocumento);
        Assert.Equal(person.TipoDocumento, company.TipoDocumento);
        Assert.Equal(expected, person.NumeroDocumento);
        Assert.Equal(expected, company.NumeroDocumento);
        Assert.Equal(expected, DocumentIdentity.NormalizeNumber(expected));
    }

    [Theory]
    [InlineData("CC", " 001.23-4 ", "001234")]
    [InlineData("CE", "ab 12", "AB12")]
    [InlineData("NIT", " 900.123-4 ", "9001234")]
    [InlineData("PP", " ab-12 ", "ab-12")]
    [InlineData("OTRO", " ab/12 ", "ab/12")]
    public void ComparisonKeyPreservesOriginalWhileNormalizingOnlyApprovedTypes(string type, string value, string expected)
        => Assert.Equal(expected, DocumentIdentity.ComparisonKey(type, value));

    [Theory]
    [InlineData("---")]
    [InlineData("12/34")]
    [InlineData("Å123")]
    public void InvalidKnownFormatsAreRejected(string value)
        => Assert.Throws<BusinessException>(() => DocumentIdentity.ComparisonKey("CC", value));
}
