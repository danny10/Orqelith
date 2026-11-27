using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Services;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Services;
using OrqelithCommon.Exceptions;
using Xunit;
namespace OrqelithAuth.Tests;

public sealed class PersonalRegistrationTests
{
    private static DatosPersonalesDto Profile() => new()
    {
        PrimerNombre = " Ana ",
        PrimerApellido = "Pérez",
        PaisDocumento = "CO",
        TipoDocumento = "CC",
        NumeroDocumento = "12.345-678",
        Sexo = "F",
        FechaNacimiento = new DateOnly(1990, 1, 1)
    };
    [Fact]
    public void Profile_NormalizesAndPreservesOptionalFields()
    {
        var u = new Usuario();
        DatosPersonales.Apply(u, Profile());
        Assert.Equal("Ana Pérez", u.NombreCompleto);
        Assert.Equal("12345678", u.NumeroDocumento);
        Assert.Equal("F", u.Sexo);
        Assert.Equal<DateOnly?>(new DateOnly(1990, 1, 1), u.FechaNacimiento);
        Assert.Null(u.SegundoNombre);
    }
    [Theory]
    [InlineData("ZZ", "CC", "1")]
    [InlineData("CO", "BAD", "1")]
    [InlineData("CO", "CC", "!@#")]
    public void Profile_RejectsInvalidDocuments(string country, string type, string number)
    {
        var p = Profile();
        p.PaisDocumento = country;
        p.TipoDocumento = type;
        p.NumeroDocumento = number;
        Assert.Throws<BusinessException>(() => DatosPersonales.Validate(p));
    }
    [Fact]
    public void Profile_RejectsFutureBirthDate()
    {
        var p = Profile();
        p.FechaNacimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1));
        Assert.Throws<BusinessException>(() => DatosPersonales.Validate(p));
    }
    [Fact]
    public void Provision_RequiresMatchAndProfile()
    {
        var d = new AltaUsuarioOrganizacionDto
        {
            Email = "a@example.test",
            Password = "TestOnlyPassword123!",
            ConfirmarPassword = "TestOnlyPassword123?",
            DatosPersonales = Profile(),
            EnviarInvitacion = false
        };
        Assert.False(Valid(d));
        d.ConfirmarPassword = d.Password;
        Assert.True(Valid(d));
        d.DatosPersonales = null;
        Assert.False(Valid(d));
    }
    [Fact]
    public void Provision_InvitationAllowsBothPasswordsMissing()
    {
        var d = new AltaUsuarioOrganizacionDto
        {
            Email = "a@example.test",
            DatosPersonales = Profile(),
            EnviarInvitacion = true
        };
        Assert.True(Valid(d));
        d.ConfirmarPassword = "TestOnlyPassword123!";
        Assert.False(Valid(d));
    }
    [Fact]
    public void Link_RejectsPersonalProfile()
    {
        var d = new AltaUsuarioOrganizacionDto
        {
            Email = "a@example.test",
            DatosPersonales = Profile(),
            VincularExistente = true,
            EnviarInvitacion = false
        };
        Assert.False(Valid(d));
    }
    [Fact]
    public void Profile_RejectsUnknownFields()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DatosPersonalesDto>("{\"Activo\":false}"));
    }
    [Fact]
    public void Company_RequiresLegalIdentification()
    {
        Assert.Throws<BusinessException>(() => OrganizacionDatos.ValidateCreation(new() { Nombre = "Demo" }));
        OrganizacionDatos.ValidateCreation(new()
        {
            Nombre = "Demo",
            RazonSocial = "Demo SAS",
            Pais = "CO",
            TipoIdentificacion = "NIT",
            NumeroIdentificacion = "900000001"
        });
    }
    private static bool Valid(AltaUsuarioOrganizacionDto dto) => Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true);
}
