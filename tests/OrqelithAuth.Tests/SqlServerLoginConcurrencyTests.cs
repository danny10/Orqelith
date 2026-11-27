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
    public async Task FiveConcurrentWrongPasswords_LockExactlyOnce()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("Falta conexión SQL de prueba."));
        var host = cs.DataSource.Trim().ToLowerInvariant();
        if (!(host is "localhost" or "." or "(local)" or "127.0.0.1" || host.StartsWith("localhost\\") || host.StartsWith(".\\")))
            throw new InvalidOperationException("Solo SQL local.");
        cs.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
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
                LockoutEnabled = true
            };
            Assert.True((await setup.ServiceProvider.GetRequiredService<UserManager<Usuario>>().CreateAsync(user, "TestPassword123!")).Succeeded);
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
            Assert.Equal(4, results.Count(x => x == "Credenciales inválidas."));
            Assert.Single(results, x => x.StartsWith("Cuenta temporalmente bloqueada", StringComparison.Ordinal));
            db.ChangeTracker.Clear();
            var actual = await db.Users.SingleAsync(x => x.Id == user.Id);
            Assert.Equal(0, actual.AccessFailedCount);
            Assert.True(actual.LockoutEnd > DateTimeOffset.UtcNow);
            Assert.Empty(await db.RefreshTokens.ToListAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
