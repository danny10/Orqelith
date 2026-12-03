using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Moq;
using OrqelithAuth.Modules.MFA.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class MfaCredentialTests
{
    private static Mock<UserManager<Usuario>> CreateManager() =>
        new Mock<UserManager<Usuario>>(Mock.Of<IUserStore<Usuario>>(), null!, null!, null!, null!, null!, null!, null!, null!);

    private static Mock<UserManager<Usuario>> CreateTotpManager(Usuario user)
    {
        var manager = CreateManager();
        manager.Setup(x => x.GetAuthenticatorKeyAsync(user)).ReturnsAsync("SYNTHETICKEY");
        manager.Setup(x => x.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, It.IsAny<string>())).ReturnsAsync(true);
        manager.Setup(x => x.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);
        return manager;
    }
    [Fact]
    public async Task TotpAcceptedOnceEvenAfterAnotherCodeIsUsed()
    {
        var user = new Usuario { Id = Guid.NewGuid() };
        var manager = CreateTotpManager(user);
        Assert.True(await MfaCredentialService.ConsumeTotpAsync(manager.Object, user, "123456"));
        Assert.True(await MfaCredentialService.ConsumeTotpAsync(manager.Object, user, "654321"));
        Assert.False(await MfaCredentialService.ConsumeTotpAsync(manager.Object, user, "123456"));
        Assert.False(await MfaCredentialService.ConsumeTotpAsync(manager.Object, user, " 123456"));
        using var state = System.Text.Json.JsonDocument.Parse(user.MfaReplayState!);
        Assert.All(state.RootElement.EnumerateArray(), item => Assert.Equal(64, item.GetProperty("Hash").GetString()!.Length));
    }

    [Fact]
    public async Task ReplayRetentionUsesClockAndRejectsClockRollback()
    {
        var user = new Usuario { Id = Guid.NewGuid() };
        var manager = CreateTotpManager(user);
        var start = DateTimeOffset.Parse("2026-11-30T12:00:00Z");
        var clock = new TestClock(start);
        Assert.True(await MfaCredentialService.ConsumeTotpAsync(manager.Object, user, "123456", clock));
        clock.Now = start.AddSeconds(-1);
        Assert.False(await MfaCredentialService.ConsumeTotpAsync(manager.Object, user, "654321", clock));
        clock.Now = start.AddSeconds(179);
        Assert.False(await MfaCredentialService.ConsumeTotpAsync(manager.Object, user, "123456", clock));
        clock.Now = start.AddSeconds(180);
        // Identity mock accepts this synthetic value; this checks only persisted replay retention.
        Assert.True(await MfaCredentialService.ConsumeTotpAsync(manager.Object, user, "123456", clock));
    }

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task RecoveryCodesAreHashedConsumedAndReplaced()
    {
        var user = new Usuario { Id = Guid.NewGuid() };
        var manager = CreateManager();
        manager.Setup(x => x.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);
        var codes = await MfaCredentialService.GenerateRecoveryCodesAsync(manager.Object, user);
        Assert.Equal(10, codes.Length);
        Assert.Equal(10, codes.Distinct().Count());
        Assert.All(codes, code => Assert.DoesNotContain(code, user.MfaRecoveryHashes!));
        Assert.True(await MfaCredentialService.ConsumeLoginFactorAsync(manager.Object, user, codes[0]));
        Assert.False(await MfaCredentialService.ConsumeLoginFactorAsync(manager.Object, user, codes[0]));
        var replacement = await MfaCredentialService.GenerateRecoveryCodesAsync(manager.Object, user);
        Assert.False(await MfaCredentialService.ConsumeLoginFactorAsync(manager.Object, user, codes[1]));
        Assert.True(await MfaCredentialService.ConsumeLoginFactorAsync(manager.Object, user, replacement[0]));
    }

    [Fact]
    public async Task MissingAuthenticatorKeyDoesNotConsumeOrPersistCode()
    {
        var user = new Usuario { Id = Guid.NewGuid() };
        var manager = CreateTotpManager(user);
        manager.Setup(x => x.GetAuthenticatorKeyAsync(user)).ReturnsAsync((string?)null);
        Assert.False(await MfaCredentialService.ConsumeTotpAsync(manager.Object, user, "123456"));
        Assert.Null(user.MfaReplayState);
        manager.Verify(x => x.UpdateAsync(user), Times.Never);
    }

    [Fact]
    public async Task FailedPersistenceNeverReportsTotpSuccess()
    {
        var user = new Usuario { Id = Guid.NewGuid() };
        var manager = CreateTotpManager(user);
        manager.Setup(x => x.UpdateAsync(user)).ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = "SyntheticFailure" }));
        await Assert.ThrowsAsync<BusinessException>(() => MfaCredentialService.ConsumeTotpAsync(manager.Object, user, "123456"));
        manager.Verify(x => x.UpdateAsync(user), Times.Once);
    }

    [Fact]
    public async Task InvalidRecoverySyntaxDoesNotPersistOrInvokeTotp()
    {
        var user = new Usuario { Id = Guid.NewGuid() };
        var manager = CreateManager();
        Assert.False(await MfaCredentialService.ConsumeLoginFactorAsync(manager.Object, user, new string('z', 32)));
        Assert.False(await MfaCredentialService.ConsumeLoginFactorAsync(manager.Object, user, "12345"));
        manager.Verify(x => x.VerifyTwoFactorTokenAsync(user, It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        manager.Verify(x => x.UpdateAsync(user), Times.Never);
    }

    [Theory]
    [InlineData(Roles.AdministradorGlobal, true)]
    [InlineData(Roles.AdministradorEmpresa, true)]
    [InlineData(Roles.Operador, false)]
    [InlineData(Roles.Consulta, false)]
    public void ClientesRequiresAdministrativeRoleEvenWithOldClaim(string role, bool expected)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] {
            new Claim(ClaimTypes.Role, role), new Claim(Permissions.ClaimType, Permissions.ClientesRead)
        }, "test"));
        Assert.Equal(expected, principal.HasPolicyGrant(Permissions.ClientesRead));
        Assert.DoesNotContain(Permissions.ClientesRead, Permissions.OperatorAllowlist);
        Assert.DoesNotContain(Permissions.ClientesRead, Permissions.ConsultaAllowlist);
    }
}
