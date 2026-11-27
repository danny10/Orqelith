using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Moq;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Repository;
using OrqelithCommon.Security;
using OrqelithCommon.Exceptions;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Auth.Repository;
using OrqelithAuth.Modules.Users.Entities;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class AuthSqlServerFactAttribute : FactAttribute
{
    public AuthSqlServerFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("ORQELITH_ENABLE_SQL_TESTS") != "1")
            Skip = "Prueba SQL aislada: configurar ORQELITH_ENABLE_SQL_TESTS y ORQELITH_TEST_SQL_CONNECTION.";
    }
}

public class SqlServerRefreshSecurityTests
{
    [AuthSqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task DosRenovacionesConcurrentes_SoloUnaPuedeConsumirElToken()
    {
        var raw = Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("Falta ORQELITH_TEST_SQL_CONNECTION.");
        var csb = new SqlConnectionStringBuilder(raw);
        var host = csb.DataSource.Trim();
        var local = host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                    host.Equals(".", StringComparison.OrdinalIgnoreCase) ||
                    host.Equals("(local)", StringComparison.OrdinalIgnoreCase) ||
                    host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                    host.StartsWith(".\\", StringComparison.OrdinalIgnoreCase) ||
                    host.StartsWith("localhost\\", StringComparison.OrdinalIgnoreCase);
        if (!local)
            throw new InvalidOperationException("Las pruebas solo admiten SQL Server local.");
        csb.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
        csb.ApplicationName = "Orqelith_Auth_xUnit";
        var options = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(csb.ConnectionString).Options;
        var userId = Guid.NewGuid();
        var tokenId = Guid.NewGuid();
        var sesionId = Guid.NewGuid();
        var tokenHash = Guid.NewGuid().ToString("N").PadRight(64, 'A');
        await using (var setup = new AuthDbContext(options))
            await setup.Database.EnsureCreatedAsync();
        try
        {
            await using (var db = new AuthDbContext(options))
            {
                db.Users.Add(new Usuario
                {
                    Id = userId,
                    UserName = "test@local.example",
                    NormalizedUserName = "TEST@LOCAL.EXAMPLE",
                    Email = "test@local.example",
                    NormalizedEmail = "TEST@LOCAL.EXAMPLE",
                    NombreCompleto = "Prueba Auth",
                    Activo = true
                });
                db.RefreshTokens.Add(new RefreshToken
                {
                    Id = tokenId,
                    UsuarioId = userId,
                    SesionId = sesionId,
                    TokenHash = tokenHash,
                    ExpiraUtc = DateTimeOffset.UtcNow.AddHours(8),
                    InicioSesionUtc = DateTimeOffset.UtcNow,
                    UltimaActividadUtc = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync();
            }

            async Task<bool> RotarAsync()
            {
                await using var db = new AuthDbContext(options);
                var repo = new RefreshTokenRepository(db);
                return await repo.TryRotateAsync(tokenId, new RefreshToken
                {
                    UsuarioId = userId,
                    SesionId = sesionId,
                    TokenHash = Guid.NewGuid().ToString("N").PadRight(64, 'B'),
                    ExpiraUtc = DateTimeOffset.UtcNow.AddHours(8),
                    InicioSesionUtc = DateTimeOffset.UtcNow,
                    UltimaActividadUtc = DateTimeOffset.UtcNow
                });
            }
            var successes = await Task.WhenAll(RotarAsync(), RotarAsync());
            Assert.Single(successes, x => x);
            await using (var verify = new AuthDbContext(options))
            {
                Assert.Equal(2, await verify.RefreshTokens.CountAsync());
                Assert.Equal(1, await verify.RefreshTokens.CountAsync(x => x.RevocadoUtc != null));
            }
        }
        finally
        {
            await using var db = new AuthDbContext(options);
            await db.Database.EnsureDeletedAsync();
        }
    }

    [AuthSqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task EntregaInterrumpida_Concurrente_RecuperaMismoSucesor_SinReactivarRevocados()
    {
        var raw = Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("Falta ORQELITH_TEST_SQL_CONNECTION.");
        var csb = new SqlConnectionStringBuilder(raw);
        if (!string.Equals(csb.DataSource, "localhost", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(csb.InitialCatalog, "master", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Solo SQL local aislado (localhost/master).");
        csb.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
        csb.ApplicationName = "Orqelith_Auth_RefreshDelivery_xUnit";
        var options = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(csb.ConnectionString).Options;
        var userId = Guid.NewGuid();
        var sid = Guid.NewGuid();
        var ctx = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var original = JwtFunctions.NewRefreshToken();
        var attempt = new BrowserRefreshAttempt(Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N"),
            Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
        var jwt = new JwtFunctions(Options.Create(new JwtOptions
        {
            Key = new string('k', 48),
            Issuer = "test",
            Audience = "test"
        }));
        await using (var setup = new AuthDbContext(options))
            await setup.Database.EnsureCreatedAsync();
        try
        {
            await using (var db = new AuthDbContext(options))
            {
                db.Users.Add(new Usuario
                {
                    Id = userId,
                    UserName = "refresh@example.test",
                    NormalizedUserName = "REFRESH@EXAMPLE.TEST",
                    Email = "refresh@example.test",
                    NormalizedEmail = "REFRESH@EXAMPLE.TEST",
                    NombreCompleto = "Refresh Test",
                    Activo = true,
                    TwoFactorEnabled = true
                });
                db.RefreshTokens.Add(new RefreshToken
                {
                    UsuarioId = userId,
                    SesionId = sid,
                    ContextoId = ctx,
                    TokenHash = JwtFunctions.Hash(original),
                    InicioSesionUtc = now.AddMinutes(-5),
                    UltimaActividadUtc = now.AddMinutes(-1),
                    MfaVerificadaUtc = DateTimeOffset.FromUnixTimeSeconds(now.ToUnixTimeSeconds()),
                    ExpiraUtc = now.AddMinutes(475)
                });
                await db.SaveChangesAsync();
            }
            async Task<AuthResponseDto> Refresh(BrowserRefreshAttempt? proof)
            {
                await using var db = new AuthDbContext(options);
                var manager = new Mock<UserManager<Usuario>>(Mock.Of<IUserStore<Usuario>>(), null!, null!, null!, null!, null!, null!, null!, null!);
                manager.Setup(x => x.IsInRoleAsync(It.IsAny<Usuario>(), global::OrqelithCommon.Constants.Roles.AdministradorGlobal)).ReturnsAsync(true);
                manager.Setup(x => x.GetRolesAsync(It.IsAny<Usuario>())).ReturnsAsync(new List<string> { global::OrqelithCommon.Constants.Roles.AdministradorGlobal });
                var auth = new AuthService(manager.Object, Mock.Of<IUsuarioRepository>(), new RefreshTokenRepository(db), jwt, db);
                return await auth.RefreshAsync(new RefreshTokenDto
                {
                    RefreshToken = original,
                    BrowserAttempt = proof
                });
            }
            // Both independent requests present the same original cookie and operation id.
            // The second must recover the existing successor, not create another session/token.
            var responses = await Task.WhenAll(Refresh(attempt), Refresh(attempt));
            Assert.Equal(responses[0].RefreshToken, responses[1].RefreshToken);
            Assert.All(responses, response => Assert.Equal(ctx, response.ContextId));
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => Refresh(null));
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => Refresh(new BrowserRefreshAttempt(attempt.Handle, Guid.NewGuid().ToString("N"), attempt.Proof)));
            await using (var verify = new AuthDbContext(options))
            {
                var tokens = await verify.RefreshTokens.AsNoTracking().Where(x => x.SesionId == sid).ToListAsync();
                Assert.Equal(2, tokens.Count);
                var active = Assert.Single(tokens, x => x.RevocadoUtc is null);
                Assert.Equal(JwtFunctions.Hash(responses[0].RefreshToken), active.TokenHash);
                Assert.Equal(now.AddMinutes(-1), active.UltimaActividadUtc);
                Assert.Equal(now.AddMinutes(-5), active.InicioSesionUtc);
                Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(now.ToUnixTimeSeconds()), active.MfaVerificadaUtc);
                Assert.Equal(1, await new RefreshTokenRepository(verify).RevokeSessionAsync(userId, sid));
            }
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => Refresh(attempt));
        }
        finally
        {
            await using var db = new AuthDbContext(options);
            await db.Database.EnsureDeletedAsync();
        }
    }

}
