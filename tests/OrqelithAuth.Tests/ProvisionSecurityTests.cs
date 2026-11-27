using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using OrqelithAuth.Modules.Organizaciones.Dto;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class ProvisionSecurityTests
{
    [Theory]
    [InlineData("Injected name", null, false)]
    [InlineData(null, "TestOnlyPassword123!", false)]
    [InlineData(null, null, true)]
    [InlineData("", null, false)]
    public void Link_RejectsFieldsThatCanAlterExistingAccount(string? name, string? password, bool invitation)
    {
        var dto = new AltaUsuarioOrganizacionDto
        {
            Email = "test@example.test",
            VincularExistente = true,
            NombreCompleto = name,
            Password = password,
            EnviarInvitacion = invitation
        };
        Assert.False(Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true));
    }
    [Fact]
    public void Link_OnlyEmailAndExplicitModeIsValid()
    {
        var dto = new AltaUsuarioOrganizacionDto
        {
            Email = "test@example.test",
            VincularExistente = true,
            EnviarInvitacion = false
        };
        Assert.True(Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true));
    }
    [Fact]
    public void Provision_RejectsUnknownRoleOrMfaFields()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<AltaUsuarioOrganizacionDto>(
            "{\"Email\":\"test@example.test\",\"VincularExistente\":true,\"MfaHabilitado\":false}"));
    }
}
