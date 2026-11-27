using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Auth.Repository;
using OrqelithAuth.Modules.Users.Entities;
using Xunit;

namespace OrqelithAuth.Tests;

public class SqlServerSessionRevocationTests
{
    [AuthSqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task RevocarUnaSesion_NoRevocaOtraNiPermiteReutilizarToken()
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
            throw new InvalidOperationException("Solo SQL local aislado.");
        csb.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
        csb.ApplicationName = "Orqelith_Auth_Revocacion_xUnit";
        var options = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(csb.ConnectionString).Options;
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var firstSession = Guid.NewGuid();
        var secondSession = Guid.NewGuid();
        var firstRefresh = new RefreshToken
        {
            UsuarioId = ownerId,
            SesionId = firstSession,
            TokenHash = Guid.NewGuid().ToString("N").PadRight(64, 'A'),
            ExpiraUtc = DateTimeOffset.UtcNow.AddHours(8),
            InicioSesionUtc = DateTimeOffset.UtcNow,
            UltimaActividadUtc = DateTimeOffset.UtcNow
        };
        await using (var setup = new AuthDbContext(options))
            await setup.Database.EnsureCreatedAsync();
        try
        {
            await using (var db = new AuthDbContext(options))
            {
                db.Users.Add(new Usuario
                {
                    Id = ownerId,
                    UserName = "owner@demo.local",
                    NormalizedUserName = "OWNER@DEMO.LOCAL",
                    Email = "owner@demo.local",
                    NormalizedEmail = "OWNER@DEMO.LOCAL",
                    NombreCompleto = "Propietario",
                    Activo = true
                });
                db.Users.Add(new Usuario
                {
                    Id = otherId,
                    UserName = "other@demo.local",
                    NormalizedUserName = "OTHER@DEMO.LOCAL",
                    Email = "other@demo.local",
                    NormalizedEmail = "OTHER@DEMO.LOCAL",
                    NombreCompleto = "Otro",
                    Activo = true
                });
                db.RefreshTokens.Add(firstRefresh);
                db.RefreshTokens.Add(new RefreshToken
                {
                    UsuarioId = ownerId,
                    SesionId = secondSession,
                    TokenHash = Guid.NewGuid().ToString("N").PadRight(64, 'B'),
                    ExpiraUtc = DateTimeOffset.UtcNow.AddHours(8),
                    InicioSesionUtc = DateTimeOffset.UtcNow,
                    UltimaActividadUtc = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync();
            }
            await using var read = new AuthDbContext(options);
            var repository = new RefreshTokenRepository(read);
            Assert.True(await repository.IsSessionActiveAsync(ownerId, firstSession));
            Assert.False(await repository.IsSessionActiveAsync(otherId, firstSession));
            Assert.Equal(0, await repository.RevokeSessionAsync(otherId, firstSession));
            Assert.Equal(1, await repository.RevokeSessionAsync(ownerId, firstSession));
            Assert.False(await repository.IsSessionActiveAsync(ownerId, firstSession));
            Assert.True(await repository.IsSessionActiveAsync(ownerId, secondSession));
            Assert.False(await repository.TryRotateAsync(firstRefresh.Id, new RefreshToken
            {
                UsuarioId = ownerId,
                SesionId = firstSession,
                TokenHash = Guid.NewGuid().ToString("N").PadRight(64, 'C'),
                ExpiraUtc = DateTimeOffset.UtcNow.AddDays(5)
            }));
            Assert.Equal(1, await repository.RevokeAllSessionsAsync(ownerId));
            Assert.False(await repository.IsSessionActiveAsync(ownerId, secondSession));
        }
        finally
        {
            await using var cleanup = new AuthDbContext(options);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }
}
