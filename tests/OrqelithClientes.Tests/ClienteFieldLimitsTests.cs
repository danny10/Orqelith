using System.ComponentModel.DataAnnotations;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Mapper;
using OrqelithCommon.Contracts.Clientes;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class ClienteFieldLimitsTests
{
    [Fact]
    public void PersonaNatural_LongitudesMaximas_ConservaNombreCompleto()
    {
        var dto = new CreatePersonaDto
        {
            TipoPersona = TipoPersona.Natural,
            TipoDocumento = "CC",
            NumeroDocumento = "1000",
            Nombres = new string('A', 120),
            Apellidos = new string('B', 120),
            Email = "cliente@example.test"
        };
        var errors = new List<ValidationResult>();
        Assert.True(Validator.TryValidateObject(dto, new ValidationContext(dto), errors, true));

        var response = PersonaMapper.ToResponse(PersonaMapper.ToEntity(dto));

        Assert.Equal(241, response.NombreDisplay.Length);
        Assert.Equal(ClienteFieldLimits.NombreDisplay, response.NombreDisplay.Length);
        Assert.Equal($"{dto.Nombres} {dto.Apellidos}", response.NombreDisplay);
    }

    [Theory]
    [InlineData(120, true)]
    [InlineData(121, false)]
    public void PersonaNatural_ValidacionDeNombres_ConservaLimites(int length, bool expected)
    {
        var dto = new UpdatePersonaDto
        {
            RowVersion = new byte[8],
            Nombres = new string('A', length),
            Apellidos = new string('B', length),
            Email = "cliente@example.test"
        };
        var errors = new List<ValidationResult>();

        Assert.Equal(expected, Validator.TryValidateObject(dto, new ValidationContext(dto), errors, true));
        if (!expected)
        {
            Assert.Contains(errors, error => error.MemberNames.Contains(nameof(UpdatePersonaDto.Nombres)));
            Assert.Contains(errors, error => error.MemberNames.Contains(nameof(UpdatePersonaDto.Apellidos)));
        }
    }

    [Fact]
    public void PersonaJuridica_LongitudMaxima_ConservaRazonSocial()
    {
        var dto = new CreatePersonaDto
        {
            TipoPersona = TipoPersona.Juridica,
            TipoDocumento = "NIT",
            NumeroDocumento = "1000",
            RazonSocial = new string('E', 240),
            Email = "empresa@example.test"
        };
        var errors = new List<ValidationResult>();
        Assert.True(Validator.TryValidateObject(dto, new ValidationContext(dto), errors, true));

        var response = PersonaMapper.ToResponse(PersonaMapper.ToEntity(dto));

        Assert.Equal(dto.RazonSocial, response.NombreDisplay);
        Assert.Equal(240, response.NombreDisplay.Length);
    }
}
