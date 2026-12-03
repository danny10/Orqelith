using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Orqelith.Tests.Shared;
using OrqelithAuth.Modules.Auth.Controllers;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.EmailSecurity.Services;
using OrqelithAuth.Modules.MFA.Services;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Services;
using OrqelithAuth.Modules.Password.Services;
using OrqelithCommon.Dto;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class AdministrativeTransportTests
{
    [Fact]
    public async Task MfaEnableRejectsMalformedCodeAndForwardsAuthenticatedUser()
    {
        var mfa = new Mock<IMfaService>(MockBehavior.Strict);
        await using var host = await IsolatedHttpHost.StartAsync(typeof(MfaController), false, configure: services =>
        {
            services.AddSingleton(mfa.Object);
            services.AddScoped<BrowserSessionTransport>();
        });
        var token = host.Token();
        var actor = Guid.Parse(new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.Single(c => c.Type == ClaimTypes.NameIdentifier).Value);
        using var bad = await host.SendAsync(HttpMethod.Post, "/api/auth/mfa/enable", token, new
        {
            codigo = "abc"
        });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        mfa.VerifyNoOtherCalls();
        mfa.Setup(s => s.EnableAsync(actor, new MfaCodeDto("123456"), It.IsAny<string>())).Returns(Task.CompletedTask);
        using var good = await host.SendAsync(HttpMethod.Post, "/api/auth/mfa/enable", token, new
        {
            codigo = "123456"
        });
        Assert.Equal(HttpStatusCode.NoContent, good.StatusCode);
        mfa.Verify(s => s.EnableAsync(actor, new MfaCodeDto("123456"), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task RecoveryTransportDoesNotCallMailServiceForInvalidInput()
    {
        var service = new Mock<IEmailSecurityService>(MockBehavior.Strict);
        await using var host = await IsolatedHttpHost.StartAsync(typeof(EmailSecurityController), false,
            configure: services => services.AddSingleton(service.Object));
        using var invalid = await host.SendAsync(HttpMethod.Post, "/api/auth/email/recuperacion/solicitar", body: new
        {
            email = "invalid"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        service.VerifyNoOtherCalls();
        service.Setup(s => s.RequestResetAsync(new ResetRequestDto("synthetic@example.test"))).Returns(Task.CompletedTask);
        using var accepted = await host.SendAsync(HttpMethod.Post, "/api/auth/email/recuperacion/solicitar", body: new
        {
            email = "synthetic@example.test"
        });
        Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        service.Verify(s => s.RequestResetAsync(new ResetRequestDto("synthetic@example.test")), Times.Once);
    }

    [Theory]
    [InlineData(PasswordChangeOutcome.Changed, HttpStatusCode.NoContent)]
    [InlineData(PasswordChangeOutcome.IncorrectPassword, HttpStatusCode.BadRequest)]
    [InlineData(PasswordChangeOutcome.Locked, HttpStatusCode.Unauthorized)]
    [InlineData(PasswordChangeOutcome.Unauthorized, HttpStatusCode.Unauthorized)]
    public async Task PasswordChangePreservesHttpContract(PasswordChangeOutcome outcome, HttpStatusCode expected)
    {
        var service = new Mock<IPasswordService>(MockBehavior.Strict);
        var dto = new ChangePasswordDto("Synthetic-current-01", "Synthetic-new-02", "Synthetic-new-02");
        service.Setup(s => s.Validate(dto));
        service.Setup(s => s.ChangeAsync(dto, It.IsAny<ClaimsPrincipal>(), It.IsAny<string>())).ReturnsAsync(outcome);
        await using var host = await IsolatedHttpHost.StartAsync(typeof(PasswordController), false, configure: services =>
        {
            services.AddSingleton(service.Object);
            services.AddScoped<BrowserSessionTransport>();
        });
        using var response = await host.SendAsync(HttpMethod.Post, "/api/auth/password/change", host.Token(), dto);
        Assert.Equal(expected, response.StatusCode);
        service.Verify(s => s.Validate(dto), Times.Once);
        service.Verify(s => s.ChangeAsync(dto, It.IsAny<ClaimsPrincipal>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task OwnOrganizationsRouteDelegatesAuthenticatedIdentityAndPaging()
    {
        var service = new Mock<IOrganizacionesService>(MockBehavior.Strict);
        await using var host = await IsolatedHttpHost.StartAsync(typeof(OrqelithAuth.Modules.Organizaciones.Controllers.OrganizacionesController), false,
            configure: services => services.AddSingleton(service.Object));
        var token = host.Token();
        var actor = new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.Single(c => c.Type == ClaimTypes.NameIdentifier).Value;
        service.Setup(s => s.Mias(It.Is<MisOrganizacionesListRequestDto>(r => r.Pagina == 1 && r.TamanoPagina == 20),
            It.Is<ClaimsPrincipal>(p => p.FindFirst(ClaimTypes.NameIdentifier)!.Value == actor), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResponseDto<MisOrganizacionesItemDto>(1, 20, 0, 0, Array.Empty<MisOrganizacionesItemDto>()));
        using var response = await host.SendAsync(HttpMethod.Post, "/api/organizaciones/mias", token, new
        {
            pagina = 1,
            tamanoPagina = 20
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        service.VerifyAll();
    }
}
