using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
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
                    Id = userId, UserName = "test@local.example", NormalizedUserName = "TEST@LOCAL.EXAMPLE",
                    Email = "test@local.example", NormalizedEmail = "TEST@LOCAL.EXAMPLE",
                    NombreCompleto = "Prueba Auth", Activo = true
                });
                db.RefreshTokens.Add(new RefreshToken
                {
                    Id = tokenId, UsuarioId = userId, SesionId = sesionId, TokenHash = tokenHash,
                    ExpiraUtc = DateTimeOffset.UtcNow.AddHours(8),
                    InicioSesionUtc = DateTimeOffset.UtcNow, UltimaActividadUtc = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync();
            }

            async Task<bool> RotarAsync()
            {
                await using var db = new AuthDbContext(options);
                var repo = new RefreshTokenRepository(db);
                return await repo.TryRotateAsync(tokenId, new RefreshToken
                {
                    UsuarioId = userId, SesionId = sesionId,
                    TokenHash = Guid.NewGuid().ToString("N").PadRight(64, 'B'),
                    ExpiraUtc = DateTimeOffset.UtcNow.AddHours(8),
                    InicioSesionUtc = DateTimeOffset.UtcNow, UltimaActividadUtc = DateTimeOffset.UtcNow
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
}
