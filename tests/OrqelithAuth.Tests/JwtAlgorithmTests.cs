using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class JwtAlgorithmTests
{
    [Theory]
    [InlineData(SecurityAlgorithms.HmacSha256, true)]
    [InlineData(SecurityAlgorithms.HmacSha384, false)]
    [InlineData(SecurityAlgorithms.HmacSha512, false)]
    [InlineData("none", false)]
    public async Task Validation_OnlyAcceptsHs256(
        string algorithm,
        bool expected)
    {
        const string issuer = "Orqelith.Tests";
        const string audience = "Orqelith.Api.Tests";

        var key = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Jwt:Issuer"] = issuer,
                    ["Jwt:Audience"] = audience,
                    ["Jwt:Key"] = key
                })
            .Build();

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddOrqelithJwt(configuration);

        using var provider = services.BuildServiceProvider();

        var options = provider
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);

        var parameters = options.TokenValidationParameters;

        Assert.Equal(
            SecurityAlgorithms.HmacSha256,
            Assert.Single(parameters.ValidAlgorithms!));

        var signingKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(key));

        var credentials = algorithm == "none"
            ? null
            : new SigningCredentials(signingKey, algorithm);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        var encoded = new JwtSecurityTokenHandler()
            .WriteToken(token);

        var handler = new JsonWebTokenHandler();

        var result = await handler.ValidateTokenAsync(
            encoded,
            parameters);

        Assert.Equal(expected, result.IsValid);

        if (algorithm != "none" && !expected)
        {
            var control = parameters.Clone();
            control.ValidAlgorithms = null;

            var controlResult = await handler.ValidateTokenAsync(
                encoded,
                control);

            Assert.True(controlResult.IsValid);
        }
    }
}
