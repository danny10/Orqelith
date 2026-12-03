using Orqelith.Tests.Shared;
using OrqelithAuth.Modules.Users.Services;
using OrqelithAuth.Modules.EspacioPersonal.Repository;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithAuth.Modules.Auth.Repository;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Services;
using OrqelithAuth.Modules.Personal.Services;
using OrqelithAuth.Modules.Personal.Dto;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Repository;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerPersonalAccountTests
{
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task PersonalAdmissionIsIndependentButNeverBypassesSuspensionOrBusinessPermissions()
    {
        var cs = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("Falta SQL de prueba."), "OrqelithAuthTests_", SqlTestHost.LocalInstance);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AuthDbContext>(o => o.UseSqlServer(cs.ConnectionString));
        services.AddIdentityCore<Usuario>(o => o.User.RequireUniqueEmail = true).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AuthDbContext>();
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
            await db.Database.MigrateAsync();
            Assert.False(db.Database.HasPendingModelChanges());
            var manager = setup.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
            var service = new Phase1TestServices(db, manager).Personal;
            ClaimsPrincipal Actor(string role, bool mfa = true) => new(new ClaimsIdentity(new[]{
new Claim(ClaimTypes.NameIdentifier,Guid.NewGuid().ToString()),
new Claim(ClaimTypes.Role,role),
new Claim("amr",mfa?"mfa":"pwd")
}, "test"));
            var admin = Actor("AdministradorGlobal");
            const string password = "TestPassword123!";
            var request = new AltaCuentaPersonalDto(new AltaUsuarioOrganizacionDto
            {
                Email = "individual@example.test",
                Password = password,
                ConfirmarPassword = password,
                EnviarInvitacion = false,
                DatosPersonales = new DatosPersonalesDto
                {
                    PrimerNombre = "Persona",
                    PrimerApellido = "Prueba",
                    PaisDocumento = "CO",
                    TipoDocumento = "CC",
                    NumeroDocumento = "87654321"
                }
            }, "Alta controlada");
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.CreatePersonalAccount(request, Actor("AdministradorEmpresa"), "test", default));
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.CreatePersonalAccount(request, Actor("AdministradorGlobal", false), "test", default));
            var account = await service.CreatePersonalAccount(request, admin, "create", default);
            Assert.True(account.CambioContrasenaPendiente);
            Assert.True(account.Activo);
            Assert.False(await db.Membresias.AnyAsync(m => m.UsuarioId == account.UsuarioId));
            Assert.Single((await service.PersonalAccounts(new PersonalAccountsListDto(1, 20, null), admin, default)).Registros);
            await Assert.ThrowsAsync<ConflictException>(() => service.CreatePersonalAccount(request, admin, "duplicate", default));
            // Login and refresh each use a separate request scope, as in the application.
            async Task<AuthResponseDto> Login(string email)
            {
                await using var scope = provider.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<AuthService>().LoginAsync(new LoginDto
                {
                    Email = email,
                    Password = password
                });
            }
            var login = await Login(request.Usuario.Email);
            Assert.True(login.CuentaPersonal);
            Assert.True(login.CambioContrasenaPendiente);
            Assert.Empty(login.Roles);
            Assert.Null(login.OrganizationId);
            var claims = new JwtSecurityTokenHandler().ReadJwtToken(login.AccessToken).Claims;
            var sid = Guid.Parse(claims.Single(c => c.Type == "sid").Value);
            await using (var scope = provider.CreateAsyncScope())
            {
                var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
                Assert.True(await auth.ValidateClaimsAsync(account.UsuarioId, sid, null, Array.Empty<string>(), Array.Empty<string>(), false, null, login.ContextId));
                Assert.False(await auth.ValidateClaimsAsync(account.UsuarioId, sid, null, new[] { "Operador" }, Array.Empty<string>(), false, null, login.ContextId));
                await Assert.ThrowsAsync<UnauthorizedAppException>(() => auth.ChangeContextAsync(account.UsuarioId, sid, Guid.NewGuid(), login.ContextId));
            }
            // Workspace creation must still enforce initial-password restriction.
            await Assert.ThrowsAsync<ForbiddenAppException>(() => new EspacioPersonalService(new EspacioPersonalRepository(db)).Crear(account.UsuarioId, new("Privado"), default));
            db.ChangeTracker.Clear();
            var user = (await manager.FindByIdAsync(account.UsuarioId.ToString()))!;
            // Simulate the existing password-change completion for testing admission after the initial change.
            user.CambioContrasenaPendiente = false;
            Assert.True((await manager.UpdateAsync(user)).Succeeded);
            var workspace = await new EspacioPersonalService(new EspacioPersonalRepository(db)).Crear(user.Id, new("Privado"), default);
            Assert.NotNull(workspace.Espacio);
            var activeLogin = await Login(request.Usuario.Email);
            await using (var scope = provider.CreateAsyncScope())
            {
                var refreshed = await scope.ServiceProvider.GetRequiredService<AuthService>().RefreshAsync(new RefreshTokenDto { RefreshToken = activeLogin.RefreshToken });
                Assert.True(refreshed.CuentaPersonal);
                Assert.Empty(refreshed.Roles);
                Assert.Null(refreshed.OrganizationId);
            }
            db.ChangeTracker.Clear();
            var version = (await db.Users.SingleAsync(u => u.Id == account.UsuarioId)).ConcurrencyStamp!;
            var disabled = await service.ChangePersonalAccount(account.UsuarioId, new(false, version, "Suspensión manual"), admin, "disable", default);
            Assert.False(disabled.Activo);
            Assert.False(await db.RefreshTokens.AnyAsync(r => r.UsuarioId == account.UsuarioId && r.RevocadoUtc == null));
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => Login(request.Usuario.Email));
            await Assert.ThrowsAsync<ConflictException>(() => service.ChangePersonalAccount(account.UsuarioId, new(true, version, "Versión anterior"), admin, "stale", default));
            var enabled = await service.ChangePersonalAccount(account.UsuarioId, new(true, disabled.Version!, "Reactivación"), admin, "enable", default);
            Assert.True(enabled.Activo);
            Assert.True((await Login(request.Usuario.Email)).CuentaPersonal);
            // A legacy orphan account with a private space is NOT eligible for personal admission.
            var orphan = new Usuario
            {
                Id = Guid.NewGuid(),
                UserName = "orphan@example.test",
                Email = "orphan@example.test",
                NombreCompleto = "Orphan",
                EmailConfirmed = true
            };
            Assert.True((await manager.CreateAsync(orphan, password)).Succeeded);
            await new EspacioPersonalService(new EspacioPersonalRepository(db)).Crear(orphan.Id, new("No habilita login"), default);
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => Login(orphan.Email!));
            Assert.Equal(3, await db.EventosAuditoria.CountAsync(a => a.Entidad == "CuentaPersonal" && a.EntidadId == account.UsuarioId.ToString() && a.OrganizacionId == null));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
