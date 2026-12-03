using Orqelith.Tests.Shared;
using OrqelithAuth.Modules.Users.Services;
using OrqelithAuth.Modules.MFA.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithAuth.Modules.Auth.Repository;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Repository;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerLoginConcurrencyTests
{
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public Task FiveConcurrentWrongPasswords_LockExactlyOnce() => VerifyConcurrentLoginAsync(false);

    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public Task RecoveryCode_ConcurrentLogin_IssuesExactlyOneSession() => VerifyConcurrentLoginAsync(true);

    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public Task RecoveryCode_AuditFailure_RollsBackConsumptionAndSession() => VerifyConcurrentLoginAsync(true, true);

    private static async Task VerifyConcurrentLoginAsync(bool recovery, bool rejectAudit = false)
    {
        var cs = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("Falta conexión SQL de prueba."), "OrqelithAuthTests_", SqlTestHost.LocalInstance);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AuthDbContext>(o => o.UseSqlServer(cs.ConnectionString));
        services.AddIdentityCore<Usuario>(o =>
        {
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            o.Lockout.AllowedForNewUsers = true;
        })
            .AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AuthDbContext>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<AuthService>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddSingleton(new JwtFunctions(Options.Create(new JwtOptions
        {
            Issuer = "test",
            Audience = "test",
            Key = new string('X', 64)
        })));
        await using var provider = services.BuildServiceProvider();
        await using var setup = provider.CreateAsyncScope();
        var db = setup.ServiceProvider.GetRequiredService<AuthDbContext>();
        try
        {
            await db.Database.EnsureCreatedAsync();
            const string email = "concurrency@example.test";
            var user = new Usuario
            {
                UserName = email,
                Email = email,
                NombreCompleto = "Concurrent test",
                Activo = true,
                EmailConfirmed = true,
                LockoutEnabled = true,
                CuentaPersonal = recovery,
                TwoFactorEnabled = recovery
            };
            var manager = setup.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
            Assert.True((await manager.CreateAsync(user, "TestPassword123!")).Succeeded);
            if (recovery)
            {
                var codes = await MfaCredentialService.GenerateRecoveryCodesAsync(manager, user);
                if (rejectAudit)
                {
                    // Only this disposable database receives the synthetic audit-write failure.
                    await db.Database.ExecuteSqlRawAsync("ALTER TABLE [AuditoriaAuth] ADD CONSTRAINT [CK_Test_RejectRecoveryAudit] CHECK ([ACCION] <> 'MFA_RECOVERY_CODE_USED')");
                    await using (var scope = provider.CreateAsyncScope())
                    {
                        var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
                        await Assert.ThrowsAsync<DbUpdateException>(() => auth.LoginAsync(new LoginDto
                        {
                            Email = email,
                            Password = "TestPassword123!",
                            CodigoMfa = codes[0]
                        }, "audit-failure"));
                    }
                    db.ChangeTracker.Clear();
                    Assert.Empty(await db.RefreshTokens.ToListAsync());
                    Assert.Empty(await db.EventosAuditoria.ToListAsync());
                    Assert.Equal(10, (await db.Users.SingleAsync(x => x.Id == user.Id)).MfaRecoveryHashes!.Split(',').Length);
                    return;
                }
                async Task<bool> TryRecovery()
                {
                    await using var scope = provider.CreateAsyncScope();
                    try
                    {
                        await scope.ServiceProvider.GetRequiredService<AuthService>().LoginAsync(new LoginDto
                        {
                            Email = email,
                            Password = "TestPassword123!",
                            CodigoMfa = codes[0]
                        }, "recovery-concurrency");
                        return true;
                    }
                    catch (UnauthorizedAppException) { return false; }
                }
                var logins = await Task.WhenAll(TryRecovery(), TryRecovery());
                Assert.Single(logins, x => x);
                db.ChangeTracker.Clear();
                Assert.Single(await db.RefreshTokens.ToListAsync());
                var updated = await db.Users.SingleAsync(x => x.Id == user.Id);
                Assert.Equal(9, updated.MfaRecoveryHashes!.Split(',').Length);
                var audit = Assert.Single(await db.EventosAuditoria.ToListAsync());
                Assert.Equal("MFA_RECOVERY_CODE_USED", audit.Accion);
                Assert.Equal(user.Id, audit.ActorId);
                Assert.Equal("recovery-concurrency", audit.TransactionId);
                Assert.Null(audit.OrganizacionId);
                Assert.Null(audit.Referencia);
                Assert.Null(audit.Entidad);
                Assert.Null(audit.EntidadId);
                Assert.Null(audit.ValoresAnteriores);
                Assert.Null(audit.ValoresNuevos);
                Assert.Null(audit.CamposModificados);
                Assert.Null(audit.Motivo);
                return;
            }
            async Task<string> Attempt()
            {
                await using var scope = provider.CreateAsyncScope();
                var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
                var ex = await Assert.ThrowsAsync<UnauthorizedAppException>(() => auth.LoginAsync(new LoginDto
                {
                    Email = email,
                    Password = "wrong"
                }));
                return ex.Message;
            }
            var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Attempt()));
            Assert.All(results, x => Assert.Equal("Credenciales inválidas.", x));
            db.ChangeTracker.Clear();
            var actual = await db.Users.SingleAsync(x => x.Id == user.Id);
            Assert.Equal(0, actual.AccessFailedCount);
            Assert.True(actual.LockoutEnd > DateTimeOffset.UtcNow);
            Assert.Empty(await db.RefreshTokens.ToListAsync());
            Assert.Empty(await db.EventosAuditoria.ToListAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
