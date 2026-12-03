using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public class JwtTests
{
    private const string Key = "ClaveLocalSoloParaPruebasDeXunit1234567890ABCDEF";
    private const string Issuer = "Orqelith.Auth.Tests";
    private const string Audience = "Orqelith.Api.Tests";

    [Fact]
    public void SessionPolicy_PreservesApprovedLimits()
    {
        Assert.Equal(15, SessionPolicy.AccessTokenMaxMinutes);
        Assert.Equal(TimeSpan.FromMinutes(30), SessionPolicy.IdleLimit);
        Assert.Equal(TimeSpan.FromHours(8), SessionPolicy.AbsoluteLimit);
    }

    [Fact]
    public void CrearJwt_IncluyeUsuarioRolesYLimitaLaExpiracionA15Minutos()
    {
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "demo@orqelith.test",
            NombreCompleto = "Prueba"
        };
        var sut = new JwtFunctions(Options.Create(new JwtOptions
        {
            Key = Key,
            Issuer = Issuer,
            Audience = Audience,
            AccessTokenMinutes = 30 // Valor antiguo: la emision se limita a 15 minutos.
        }));

        var (token, vence) = sut.CreateAccessToken(usuario, new[] { "Operador" }, Guid.NewGuid());
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal(Issuer, jwt.Issuer);
        Assert.Contains(Audience, jwt.Audiences);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.NameIdentifier && c.Value == usuario.Id.ToString());
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Operador");
        Assert.InRange((vence - DateTimeOffset.UtcNow).TotalMinutes, 14, 16);

        var parametros = new TokenValidationParameters
        {
            ValidIssuer = Issuer,
            ValidAudience = Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        var principal = new JwtSecurityTokenHandler().ValidateToken(token, parametros, out _);
        Assert.Equal(usuario.Id.ToString(), principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
    }

    [Fact]
    public void CrearJwt_ConVencimientoPasado_EsRechazado()
    {
        var sut = new JwtFunctions(Options.Create(new JwtOptions
        {
            Key = Key,
            Issuer = Issuer,
            Audience = Audience,
            AccessTokenMinutes = -30
        }));
        // JwtSecurityToken exige exp > nbf cuando se suministran ambos. Aquí no se configura nbf.
        var (token, _) = sut.CreateAccessToken(new Usuario { Id = Guid.NewGuid() }, Array.Empty<string>(), Guid.NewGuid());
        var parametros = new TokenValidationParameters
        {
            ValidIssuer = Issuer,
            ValidAudience = Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        Assert.Throws<SecurityTokenExpiredException>(() =>
            new JwtSecurityTokenHandler().ValidateToken(token, parametros, out _));
    }

    [Fact]
    public void RefreshToken_SeGeneraAleatorioYSeHashea()
    {
        var a = JwtFunctions.NewRefreshToken();
        var b = JwtFunctions.NewRefreshToken();
        Assert.NotEqual(a, b);
        Assert.NotEqual(a, JwtFunctions.Hash(a));
        Assert.Equal(64, JwtFunctions.Hash(a).Length);
        Assert.Equal(JwtFunctions.Hash(a), JwtFunctions.Hash(a));
    }

    [Fact]
    public void ConfiguracionJwt_ExigeClaveSegura()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = Issuer,
            ["Jwt:Audience"] = Audience,
            ["Jwt:Key"] = "corta"
        }).Build();
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddOrqelithJwt(config));
    }

    [Fact]
    public void ConfiguracionJwt_ValidaFirmaEmisorAudienciaYVigencia()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = Issuer,
            ["Jwt:Audience"] = Audience,
            ["Jwt:Key"] = Key,
            ["Jwt:AccessTokenMinutes"] = "30"
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOrqelithJwt(config);
        using var provider = services.BuildServiceProvider();
        var jwt = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
        var parametros = jwt.TokenValidationParameters;
        Assert.True(parametros.ValidateIssuer);
        Assert.True(parametros.ValidateAudience);
        Assert.True(parametros.ValidateIssuerSigningKey);
        Assert.True(parametros.ValidateLifetime);
        Assert.Equal(TimeSpan.FromMinutes(1), parametros.ClockSkew);
    }

    [Fact]
    public void Jwt_ExpiracionLimitadaPorFinDeSesion()
    {
        var sut = new JwtFunctions(Options.Create(new JwtOptions
        {
            Key = Key,
            Issuer = Issuer,
            Audience = Audience,
            AccessTokenMinutes = 15
        }));
        var end = DateTimeOffset.UtcNow.AddMinutes(3);
        var (jwt, expiry) = sut.CreateAccessToken(new Usuario { Id = Guid.NewGuid() },
            new[] { "Operador" }, Guid.NewGuid(), sessionEndsUtc: end);
        Assert.True(expiry <= end);
        Assert.True(new JwtSecurityTokenHandler().ReadJwtToken(jwt).ValidTo <= end.UtcDateTime);
    }
}
