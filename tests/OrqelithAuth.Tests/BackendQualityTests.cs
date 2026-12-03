using System;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using OrqelithCommon.Helpers;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class BackendQualityTests
{
    [Theory]
    [InlineData(Roles.AdministradorGlobal, true)]
    [InlineData(Roles.AdministradorEmpresa, true)]
    [InlineData(Roles.Administrador, false)]
    [InlineData(Roles.Operador, false)]
    [InlineData(Roles.Consulta, false)]
    public void AdministrativeRoleDoesNotCreatePermission(string role, bool expected)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, role) }, "test"));
        Assert.Equal(expected, principal.HasAdministrativeRole());
        Assert.False(principal.HasPermission(Permissions.ClientesRead));
    }

    [Fact]
    public void SessionLifetimePreservesStrictBoundaries()
    {
        var now = DateTimeOffset.Parse("2026-11-30T12:00:00Z");
        var expiry = now.AddMinutes(1);
        Assert.True(SessionPolicy.IsWithinLifetime(now.AddHours(-7), now.AddMinutes(-29), expiry, now));
        Assert.False(SessionPolicy.IsWithinLifetime(now.AddHours(-8), now, expiry, now));
        Assert.False(SessionPolicy.IsWithinLifetime(now.AddHours(-1), now.AddMinutes(-30), expiry, now));
        Assert.False(SessionPolicy.IsWithinLifetime(now.AddSeconds(1), now, expiry, now));
        Assert.False(SessionPolicy.IsWithinLifetime(now, now.AddSeconds(1), expiry, now));
        Assert.False(SessionPolicy.IsWithinLifetime(now, now, now, now));
        Assert.False(SessionPolicy.IsWithinLifetime(null, now, expiry, now));
        Assert.False(SessionPolicy.IsWithinLifetime(now, null, expiry, now));
    }

    [Fact]
    public void JwtExpiryUsesInjectedClockAndPreservesMaximumAndSessionLimit()
    {
        var now = DateTimeOffset.Parse("2026-11-30T12:00:00Z");
        var jwt = new JwtFunctions(Options.Create(new JwtOptions
        {
            Key = new string('k', 40),
            Issuer = "test",
            Audience = "test",
            AccessTokenMinutes = 90
        }), new FixedClock(now));
        var user = new Usuario { Id = Guid.NewGuid() };
        Assert.Equal(now.AddMinutes(15), jwt.CreateAccessToken(user, Array.Empty<string>(), Guid.NewGuid()).ExpiresAtUtc);
        Assert.Equal(now.AddMinutes(3), jwt.CreateAccessToken(user, Array.Empty<string>(), Guid.NewGuid(), sessionEndsUtc: now.AddMinutes(3)).ExpiresAtUtc);
    }

    [Theory]
    [InlineData(2601, true, false)]
    [InlineData(2627, true, false)]
    [InlineData(1205, false, true)]
    [InlineData(1222, false, false)]
    public void SqlErrorClassificationPreservesMeaning(int number, bool unique, bool deadlock)
    {
        Assert.Equal(unique, SqlServerErrorCodes.IsUniqueViolation(number));
        Assert.Equal(deadlock, SqlServerErrorCodes.IsDeadlock(number));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
    [Fact]
    public void PersonalBirthDateUsesTheProvidedClock()
    {
        var dto = new OrqelithAuth.Modules.Users.Dto.DatosPersonalesDto
        {
            PrimerNombre = "Test",
            PrimerApellido = "User",
            PaisDocumento = "CO",
            TipoDocumento = "CC",
            NumeroDocumento = "12345",
            FechaNacimiento = new DateOnly(2000, 1, 2)
        };
        var before = new FixedClock(new DateTimeOffset(2000, 1, 1, 23, 59, 59, TimeSpan.Zero));
        var at = new FixedClock(new DateTimeOffset(2000, 1, 2, 0, 0, 0, TimeSpan.Zero));
        Assert.Throws<OrqelithCommon.Exceptions.BusinessException>(() => OrqelithAuth.Modules.Users.Services.DatosPersonales.Validate(dto, before));
        OrqelithAuth.Modules.Users.Services.DatosPersonales.Validate(dto, at);
    }

    [Fact]
    public void AuditRecordUsesExplicitTenantActorResourceAndClock()
    {
        var tenant = Guid.NewGuid();
        var actor = Guid.NewGuid();
        var resource = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var audit = OrqelithCommon.Auditing.AuditRecord.Create(tenant, actor, "COBRO", resource, "ACTUALIZAR", new FixedClock(now));
        Assert.Equal(tenant, audit.OrganizacionId);
        Assert.Equal(actor, audit.ActorId);
        Assert.Equal(resource, audit.RegistroId);
        Assert.Equal("COBRO", audit.TipoRegistro);
        Assert.Equal("ACTUALIZAR", audit.Operacion);
        Assert.Equal(now, audit.FechaUtc);
    }

    [Fact]
    public void LegacyJwtCutoffUsesProvidedClockAtExactBoundary()
    {
        var cutoff = new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.Zero);
        var options = new JwtOptions
        {
            Issuer = "test",
            Audience = "test-api",
            AccessTokenMinutes = 15,
            SigningAlgorithm = Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256,
            Key = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
            AcceptLegacyUntilUtc = cutoff
        };
        JwtSigningConfiguration.Validate(options, true, new FixedClock(cutoff.AddSeconds(-1)));
        Assert.Throws<InvalidOperationException>(() => JwtSigningConfiguration.Validate(options, true, new FixedClock(cutoff)));
        var parameters = JwtSigningConfiguration.ValidationParameters(options, new FixedClock(cutoff));
        Assert.Empty(parameters.IssuerSigningKeyResolver!("test", null!, null, parameters));
    }
}
