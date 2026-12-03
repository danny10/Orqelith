using Orqelith.Tests.Shared;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Auth.Repository;
using OrqelithAuth.Modules.Users.Repository;
using OrqelithAuth.Modules.Users.Services;
using OrqelithCommon.Security;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Controllers;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.MFA.Repository;
using OrqelithAuth.Modules.MFA.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerMfaLockoutTests
{
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task ConcurrentWrongSetupPasswords_CommitAccountLockoutAndRevokeSessions()
    {
        var cs = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("SQL aislado requerido."), "OrqelithAuthTests_", SqlTestHost.LocalInstance);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AuthDbContext>(o => o.UseSqlServer(cs.ConnectionString));
        services.AddIdentityCore<Usuario>(o =>
        {
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            o.Lockout.AllowedForNewUsers = true;
        }).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AuthDbContext>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton(new JwtFunctions(Options.Create(new JwtOptions
        {
            Issuer = "test",
            Audience = "test",
            Key = new string('X', 64)
        })));
        services.AddScoped<MfaRepository>();
        services.AddScoped<MfaService>();
        await using var provider = services.BuildServiceProvider();
        await using var setup = provider.CreateAsyncScope();
        var db = setup.ServiceProvider.GetRequiredService<AuthDbContext>();
        try
        {
            await db.Database.EnsureCreatedAsync();
            const string email = "mfa-lockout@example.test";
            var user = new Usuario { UserName = email, Email = email, NombreCompleto = "MFA test", Activo = true, LockoutEnabled = true };
            Assert.True((await setup.ServiceProvider.GetRequiredService<UserManager<Usuario>>().CreateAsync(user, "TestPassword123!")).Succeeded);
            var now = DateTimeOffset.UtcNow;
            db.RefreshTokens.Add(new RefreshToken
            {
                UsuarioId = user.Id,
                SesionId = Guid.NewGuid(),
                ContextoId = Guid.NewGuid(),
                InicioSesionUtc = now,
                UltimaActividadUtc = now,
                ExpiraUtc = now.AddHours(8),
                TokenHash = JwtFunctions.Hash(JwtFunctions.NewRefreshToken())
            });
            await db.SaveChangesAsync();
            async Task Attempt()
            {
                await using var scope = provider.CreateAsyncScope();
                var mfa = scope.ServiceProvider.GetRequiredService<MfaService>();
                await Assert.ThrowsAsync<UnauthorizedAppException>(() => mfa.SetupAsync(user.Id, new MfaSetupDto("wrong")));
            }
            await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Attempt()));
            db.ChangeTracker.Clear();
            var actual = await db.Users.SingleAsync(x => x.Id == user.Id);
            Assert.True(actual.LockoutEnd > DateTimeOffset.UtcNow);
            Assert.NotNull((await db.RefreshTokens.SingleAsync(x => x.UsuarioId == user.Id)).RevocadoUtc);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
