using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SecurityHardeningTests
{
    [Fact]
    public void MfaCiphertextIsBoundToAccountAndPurpose()
    {
        var provider = new EphemeralDataProtectionProvider();
        var protection = new MfaSecretProtector(provider);
        var id = Guid.NewGuid();
        var secret = Guid.NewGuid().ToString("N");
        var encrypted = protection.Protect(id, MfaSecretProtector.Authenticator, secret);
        Assert.StartsWith(MfaSecretProtector.Prefix, encrypted);
        Assert.DoesNotContain(secret, encrypted);
        Assert.NotEqual(encrypted, protection.Protect(id, MfaSecretProtector.Authenticator, secret));
        Assert.Equal(secret, new MfaSecretProtector(provider).Unprotect(id, MfaSecretProtector.Authenticator, encrypted));
        Assert.Throws<DependencyException>(() => protection.Unprotect(Guid.NewGuid(), MfaSecretProtector.Authenticator, encrypted));
        Assert.Throws<DependencyException>(() => protection.Unprotect(id, MfaSecretProtector.RecoveryCodes, encrypted));
        Assert.Throws<DependencyException>(() => protection.Unprotect(id, MfaSecretProtector.Authenticator, secret));
        Assert.Throws<DependencyException>(() => protection.Unprotect(id, MfaSecretProtector.Authenticator, MfaSecretProtector.Prefix + "corrupted"));
    }

    [Fact]
    public void PersistedMfaKeysSurviveProviderRecreation()
    {
        var dir = Directory.CreateTempSubdirectory("OrqelithMfaTests_");
        try
        {
            var account = Guid.NewGuid();
            var original = Guid.NewGuid().ToString("N");
            var first = new MfaSecretProtector(DataProtectionProvider.Create(dir, b => b.SetApplicationName("Orqelith.Mfa.Test")));
            var ciphertext = first.Protect(account, MfaSecretProtector.Authenticator, original);
            var second = new MfaSecretProtector(DataProtectionProvider.Create(dir, b => b.SetApplicationName("Orqelith.Mfa.Test")));
            Assert.Equal(original, second.Unprotect(account, MfaSecretProtector.Authenticator, ciphertext));
            var wrongApp = new MfaSecretProtector(DataProtectionProvider.Create(dir, b => b.SetApplicationName("OtherApplication")));
            Assert.Throws<DependencyException>(() => wrongApp.Unprotect(account, MfaSecretProtector.Authenticator, ciphertext));
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task RecoveryProviderHasSeparatePurposeAndEnforcesExpiry()
    {
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            SecurityStamp = Guid.NewGuid().ToString()
        };
        var store = new Mock<IUserSecurityStampStore<Usuario>>();
        store.Setup(x => x.GetUserIdAsync(user, It.IsAny<CancellationToken>())).ReturnsAsync(user.Id.ToString());
        store.Setup(x => x.GetSecurityStampAsync(user, It.IsAny<CancellationToken>())).ReturnsAsync(user.SecurityStamp!);
        using var manager = new UserManager<Usuario>(store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        var dp = new EphemeralDataProtectionProvider();
        var logger = NullLogger<DataProtectorTokenProvider<Usuario>>.Instance;
        var options = new RecoveryTokenOptions();
        Assert.Equal(TimeSpan.FromMinutes(30), options.TokenLifespan);
        var reset = new RecoveryTokenProvider(dp, Options.Create(options), logger);
        var token = await reset.GenerateAsync("ResetPassword", manager, user);
        Assert.True(await reset.ValidateAsync("ResetPassword", token, manager, user));
        Assert.False(await reset.ValidateAsync("EmailConfirmation", token, manager, user));
        var expired = new RecoveryTokenProvider(dp, Options.Create(new RecoveryTokenOptions { TokenLifespan = TimeSpan.FromTicks(-1) }), logger);
        Assert.False(await expired.ValidateAsync("ResetPassword", token, manager, user));
        var email = new DataProtectorTokenProvider<Usuario>(dp, Options.Create(new DataProtectionTokenProviderOptions { TokenLifespan = TimeSpan.FromHours(24) }), logger);
        Assert.False(await email.ValidateAsync("ResetPassword", token, manager, user));
        var confirmation = await email.GenerateAsync("EmailConfirmation", manager, user);
        Assert.True(await email.ValidateAsync("EmailConfirmation", confirmation, manager, user));
        Assert.False(await reset.ValidateAsync("EmailConfirmation", confirmation, manager, user));
    }

    [Fact]
    public async Task GeneralRateLimitPartitionsByIpAndRejectsWithoutQueue()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["RateLimit:GeneralPermitLimit"] = "2",
            ["RateLimit:GeneralWindowSeconds"] = "60"
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOrqelithApiRateLimit(config);
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<RateLimiterOptions>>().Value;
        using var limiter = options.GlobalLimiter!;
        var a = new DefaultHttpContext();
        a.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.1");
        var b = new DefaultHttpContext();
        b.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.2");
        using var first = await limiter.AcquireAsync(a);
        using var second = await limiter.AcquireAsync(a);
        using var rejected = await limiter.AcquireAsync(a);
        using var independent = await limiter.AcquireAsync(b);
        Assert.True(first.IsAcquired);
        Assert.True(second.IsAcquired);
        Assert.False(rejected.IsAcquired);
        Assert.True(independent.IsAcquired);
        Assert.Equal(429, options.RejectionStatusCode);
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddOrqelithApiRateLimit(
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["RateLimit:GeneralPermitLimit"] = "0" }).Build()));
    }
}
