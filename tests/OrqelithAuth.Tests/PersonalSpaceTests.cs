using Microsoft.AspNetCore.Authorization;
using OrqelithAuth.Modules.Personal;
using OrqelithAuth.Modules.Personal.Services;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class PersonalSpaceTests
{
    [Fact]
    public void NormalizesName() => Assert.Equal("Mi espacio", EspacioPersonalService.NormalizarNombre(" Mi espacio "));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Nombre\nOtro")]
    public void InvalidName(string? name) => Assert.Throws<BusinessException>(() => EspacioPersonalService.NormalizarNombre(name));

    [Fact]
    public void LongNameRejected() => Assert.Throws<BusinessException>(() => EspacioPersonalService.NormalizarNombre(new string('x', 101)));

    [Fact]
    public void ControllerRequiresAuthentication() => Assert.NotEmpty(typeof(EspacioPersonalController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
}
