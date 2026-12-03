using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class RsaJwtTransitionTests
{
    private const string Legacy = "synthetic-test-only-key-0123456789-0123456789";
    private static JwtOptions OptionsFor(RSA rsa, string kid = "test-v1") => new()
    {
        Issuer = "test",
        Audience = "test",
        Key = Legacy,
        SigningAlgorithm = "RS256",
        RsaSigningKeyId = kid,
        RsaPrivateKey = Convert.ToBase64String(rsa.ExportPkcs8PrivateKey()),
        RsaPublicKeys = new()
        {
            [kid] = Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo())
        },
        RefreshDeliveryKey = "distinct-synthetic-refresh-secret-0123456789",
        AcceptLegacyUntilUtc = DateTimeOffset.UtcNow.AddMinutes(10)
    };
    private static JwtFunctions Issuer(JwtOptions config) => new(Options.Create(config));
    private static string Issue(JwtOptions config) => Issuer(config).CreateAccessToken(new Usuario { Id = Guid.NewGuid() },
        Array.Empty<string>(), Guid.NewGuid()).Token;
    private static bool Accept(string token, JwtOptions config)
    {
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        try
        {
            handler.ValidateToken(token, JwtSigningConfiguration.ValidationParameters(config), out _);
            return true;
        }
        catch (SecurityTokenException) { return false; }
    }

    [Fact]
    public void TransitionAcceptsOldAndNewThenRejectsLegacyWithoutBreakingRefresh()
    {
        using var rsa = RSA.Create(2048);
        var next = OptionsFor(rsa);
        var legacy = new JwtOptions { Issuer = next.Issuer, Audience = next.Audience, Key = Legacy };
        var oldToken = Issue(legacy);
        var newToken = Issue(next);
        Assert.Equal("RS256", new JwtSecurityTokenHandler().ReadJwtToken(newToken).Header.Alg);
        Assert.Equal("test-v1", new JwtSecurityTokenHandler().ReadJwtToken(newToken).Header.Kid);
        Assert.True(Accept(oldToken, next));
        Assert.True(Accept(newToken, next));
        var attempt = new BrowserRefreshAttempt("handle", "nonce", "proof");
        Assert.Equal(Issuer(legacy).DeriveBrowserRefresh("hash", attempt), Issuer(next).DeriveLegacyBrowserRefresh("hash", attempt));
        Assert.NotEqual(Issuer(legacy).DeriveBrowserRefresh("hash", attempt), Issuer(next).DeriveBrowserRefresh("hash", attempt));
        next.AcceptLegacyUntilUtc = DateTimeOffset.UtcNow.AddSeconds(-1);
        Assert.Null(Issuer(next).DeriveLegacyBrowserRefresh("hash", attempt));
        Assert.False(Accept(oldToken, next));
        next.AcceptLegacyUntilUtc = null;
        next.Key = "";
        Assert.True(Accept(newToken, next));
        Assert.False(Accept(oldToken, next));

    }

    [Fact]
    public async System.Threading.Tasks.Task RunningValidatorRejectsLegacyAtExactCutoffWithoutRestart()
    {
        using var rsa = RSA.Create(2048);
        var next = OptionsFor(rsa);
        var cutoff = DateTimeOffset.UtcNow.AddMinutes(5);
        next.AcceptLegacyUntilUtc = cutoff;
        var clock = new TransitionClock { Now = cutoff.AddTicks(-1) };
        var legacy = new JwtOptions { Issuer = next.Issuer, Audience = next.Audience, Key = Legacy };
        var legacyToken = Issue(legacy);
        var rsaToken = Issue(next);
        var parameters = JwtSigningConfiguration.ValidationParameters(next, clock);
        var handler = new Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler();
        Assert.True((await handler.ValidateTokenAsync(legacyToken, parameters)).IsValid);
        Assert.True((await handler.ValidateTokenAsync(rsaToken, parameters)).IsValid);
        clock.Now = cutoff;
        Assert.False((await handler.ValidateTokenAsync(legacyToken, parameters)).IsValid);
        Assert.True((await handler.ValidateTokenAsync(rsaToken, parameters)).IsValid);
    }

    private sealed class TransitionClock : TimeProvider
    {
        public DateTimeOffset Now
        {
            get; set;
        }
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public void FinalValidatorUsesOnlyPublicKeysAndRejectsMissingKidOrWrongIssuer()
    {
        using var rsa = RSA.Create(2048);
        var issuer = OptionsFor(rsa);
        JwtSigningConfiguration.Validate(issuer, true);
        var validator = new JwtOptions
        {
            Issuer = issuer.Issuer,
            Audience = issuer.Audience,
            SigningAlgorithm = "RS256",
            RsaPublicKeys = new(issuer.RsaPublicKeys, StringComparer.Ordinal)
        };
        JwtSigningConfiguration.Validate(validator, false);
        Assert.True(Accept(Issue(issuer), validator));
        issuer.Issuer = "wrong-issuer";
        Assert.False(Accept(Issue(issuer), validator));
        var key = new RsaSecurityKey(rsa) { CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false } };
        var token = new JwtSecurityToken(validator.Issuer, validator.Audience, expires: DateTime.UtcNow.AddMinutes(1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.RsaSha256));
        Assert.False(Accept(new JwtSecurityTokenHandler().WriteToken(token), validator));
    }

    [Fact]
    public void RotationSelectsExplicitKidAndRejectsUnknownOrWrongKey()
    {
        using var first = RSA.Create(2048);
        using var second = RSA.Create(2048);
        var old = OptionsFor(first, "old");
        var next = OptionsFor(second, "new");
        var oldToken = Issue(old);
        next.RsaPublicKeys.Add("old", old.RsaPublicKeys["old"]);
        Assert.True(Accept(oldToken, next));
        Assert.True(Accept(Issue(next), next));
        next.RsaPublicKeys.Remove("old");
        Assert.False(Accept(oldToken, next));
        next.RsaPublicKeys["old"] = next.RsaPublicKeys["new"];
        Assert.False(Accept(oldToken, next));
        var wrong = OptionsFor(first, "new");
        Assert.False(Accept(Issue(wrong), next));
    }

    [Fact]
    public void RejectsAlgorithmConfusionAndInvalidIssuerConfiguration()
    {
        using var rsa = RSA.Create(2048);
        var next = OptionsFor(rsa);
        var fake = new JwtSecurityToken(next.Issuer, next.Audience, expires: DateTime.UtcNow.AddMinutes(1),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(rsa.ExportSubjectPublicKeyInfo()) { KeyId = "test-v1" }, SecurityAlgorithms.HmacSha256));
        Assert.False(Accept(new JwtSecurityTokenHandler().WriteToken(fake), next));
        Assert.Throws<InvalidOperationException>(() => JwtSigningConfiguration.Validate(next, false));
        using var other = RSA.Create(2048);
        next.RsaPrivateKey = Convert.ToBase64String(other.ExportPkcs8PrivateKey());
        Assert.Throws<InvalidOperationException>(() => JwtSigningConfiguration.Validate(next, true));
    }
}
