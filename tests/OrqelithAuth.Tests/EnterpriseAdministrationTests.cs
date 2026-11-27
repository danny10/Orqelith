using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using OrqelithAuth.Modules.Auth.Controllers;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithAuth.Modules.Users.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Repository;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;
namespace OrqelithAuth.Tests;

public sealed class EnterpriseAdministrationTests
{
    private static AltaUsuarioOrganizacionDto New(string email) => new()
    {
        Email = email,
        NombreCompleto = "Prueba Usuario",
        Password = "TestOnlyPassword123!",
        ConfirmarPassword = "TestOnlyPassword123!",
        EnviarInvitacion = false,
        DatosPersonales = new()
        {
            PrimerNombre = "Prueba",
            PrimerApellido = "Usuario",
            PaisDocumento = "CO",
            TipoDocumento = "CC",
            NumeroDocumento = Guid.NewGuid().ToString("N"),
            Sexo = "NO_INDICA",
            FechaNacimiento = new DateOnly(1990, 1, 1)
        }
    };
    private static DatosOrganizacionDto Company(string name) => new()
    {
        Nombre = name,
        RazonSocial = name + " SAS",
        Pais = "CO",
        TipoIdentificacion = "NIT",
        NumeroIdentificacion = Guid.NewGuid().ToString("N")
    };
    private static ClaimsPrincipal Actor(Guid id, string role, Guid? org = null)
    {
        var claims = new List<Claim>{
new(ClaimTypes.NameIdentifier,id.ToString()),
new(ClaimTypes.Role,role),
new("amr","mfa"),
new("mfa_ts",DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()),
new(Permissions.ClaimType,Permissions.AuditoriaRead)
};
        if (org.HasValue)
            claims.Add(new("org_id", org.Value.ToString()));
        return new(new ClaimsIdentity(claims, "test"));
    }
    [Fact]
    public void NewOrganization_RejectsEmptyDuplicateAndExistingAccounts()
    {
        Assert.Throws<BusinessException>(() => OrganizacionesService.ValidateNewAdministrators([]));
        Assert.Throws<BusinessException>(() => OrganizacionesService.ValidateNewAdministrators([New("a@example.test"), New("A@example.test")]));
        var existing = New("b@example.test");
        existing.VincularExistente = true;
        Assert.Throws<BusinessException>(() => OrganizacionesService.ValidateNewAdministrators([existing]));
        OrganizacionesService.ValidateNewAdministrators([New("a@example.test"), New("b@example.test")]);
    }
    [Theory]
    [InlineData(Roles.AdministradorGlobal, true)]
    [InlineData(Roles.AdministradorEmpresa, false)]
    [InlineData(Roles.Operador, false)]
    [InlineData(Roles.Consulta, false)]
    public async Task Audit_OnlyGlobalEvenWhenPermissionClaimExists(string role, bool expected)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOrqelithJwt(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "test",
            ["Jwt:Audience"] = "test",
            ["Jwt:Key"] = new string('k', 40)
        }).Build());
        using var provider = services.BuildServiceProvider();
        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(Actor(Guid.NewGuid(), role), null, Permissions.AuditoriaRead);
        Assert.Equal(expected, result.Succeeded);
    }
    [Fact]
    public void Consulta_OnlyHasReadPermissions()
    {
        Assert.Equal(new[]{
Permissions.ClientesRead,
Permissions.CobrosRead,
Permissions.PagosRead
}, Permissions.ConsultaAllowlist);
        Assert.All(Permissions.ConsultaAllowlist, p => Assert.EndsWith(".read", p));
    }
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task EditAccess_NoOpPreservesSessions_RealChangesAndAccountRepairRevoke()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("SQL aislado requerido."));
        var host = cs.DataSource.Trim().ToLowerInvariant();
        if (!(host is "localhost" or "." or "(local)" or "127.0.0.1" || host.StartsWith("localhost\\") || host.StartsWith(".\\")))
            throw new InvalidOperationException("Solo SQL local.");
        cs.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var db = new AuthDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var store = new ProtectedIdentityUserStore(db, new MfaSecretProtector(new EphemeralDataProtectionProvider()), new IdentityErrorDescriber());
            using var manager = new UserManager<Usuario>(store, Options.Create(new IdentityOptions()), new PasswordHasher<Usuario>(), [new UserValidator<Usuario>()], [new PasswordValidator<Usuario>()], new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), null!, NullLogger<UserManager<Usuario>>.Instance);
            var global = new Usuario
            {
                Id = Guid.NewGuid(),
                NombreCompleto = "Global",
                UserName = "global@example.test",
                Email = "global@example.test",
                EmailConfirmed = true
            };
            Assert.True((await manager.CreateAsync(global, "TestOnlyPassword123!")).Succeeded);
            Assert.True((await manager.AddToRoleAsync(global, Roles.AdministradorGlobal)).Succeeded);
            var actor = Actor(global.Id, Roles.AdministradorGlobal);
            var service = new OrganizacionesService(db, manager, Mock.Of<ISecurityEmailDelivery>(), NullLogger<OrganizacionesService>.Instance);
            var a = await service.Create(new(Company("A"), [New("a1@example.test")]), actor, "create-a", default);
            var b = await service.Create(new(Company("B"), [New("b1@example.test")]), actor, "create-b", default);
            var adminA = Actor(a.Administradores[0].UsuarioId, Roles.AdministradorEmpresa, a.Id);
            var adminB = Actor(b.Administradores[0].UsuarioId, Roles.AdministradorEmpresa, b.Id);
            var op = await service.AddMember(a.Id, new(New("op@example.test"), Roles.Operador, [Permissions.CobrosCreate, Permissions.ClientesRead]), adminA, "create-op", default);
            var repository = new RefreshTokenRepository(db);
            async Task<Guid> SeedSession()
            {
                var now = DateTimeOffset.UtcNow;
                var token = new RefreshToken
                {
                    UsuarioId = op.UsuarioId,
                    OrganizacionId = a.Id,
                    TokenHash = Guid.NewGuid().ToString("N"),
                    SesionId = Guid.NewGuid(),
                    ContextoId = Guid.NewGuid(),
                    InicioSesionUtc = now,
                    UltimaActividadUtc = now,
                    ExpiraUtc = now.AddHours(8)
                };
                db.RefreshTokens.Add(token);
                await db.SaveChangesAsync();
                return token.SesionId!.Value;
            }
            var session = await SeedSession();
            var secondSession = await SeedSession();
            Assert.True(await repository.IsSessionActiveAsync(op.UsuarioId, session));
            var original = (await db.Membresias.AsNoTracking().SingleAsync(m => m.OrganizacionId == a.Id && m.UsuarioId == op.UsuarioId)).Permisos;
            var same = new CambiarMiembroDto(Roles.Operador, [Permissions.CobrosCreate, Permissions.ClientesRead, Permissions.ClientesRead], true);
            var edit = new EditarAccesoDto(same, Roles.Operador, original, true);
            // Authorization, optimistic comparison and grant validation still execute on a no-op.
            await Assert.ThrowsAsync<NotFoundException>(() => service.EditAccess(a.Id, op.UsuarioId, edit, adminB, "deny-noop", default));
            await Assert.ThrowsAsync<ConflictException>(() => service.EditAccess(a.Id, op.UsuarioId, new(same, Roles.Operador, "stale", true), actor, "stale-noop", default));
            await Assert.ThrowsAsync<BusinessException>(() => service.ChangeMember(a.Id, op.UsuarioId, new(Roles.Operador, [Permissions.UsuariosManage], true), actor, "invalid-noop", default));
            await service.EditAccess(a.Id, op.UsuarioId, edit, actor, "edit-noop", default);
            await service.ChangeMember(a.Id, op.UsuarioId, same, adminA, "direct-noop", default);
            Assert.True(await repository.IsSessionActiveAsync(op.UsuarioId, session));
            Assert.True(await repository.IsSessionActiveAsync(op.UsuarioId, secondSession));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "edit-noop" || e.TransactionId == "direct-noop"));
            Assert.Equal(original, (await db.Membresias.AsNoTracking().SingleAsync(m => m.OrganizacionId == a.Id && m.UsuarioId == op.UsuarioId)).Permisos);
            // Real grant change: preserve audit and revoke every session of the affected user.
            await service.EditAccess(a.Id, op.UsuarioId, new(new(Roles.Operador, [Permissions.ClientesRead], true), Roles.Operador, original, true), actor, "real-grant", default);
            Assert.False(await repository.IsSessionActiveAsync(op.UsuarioId, session));
            Assert.False(await repository.IsSessionActiveAsync(op.UsuarioId, secondSession));
            Assert.Equal(1, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "real-grant" && e.Accion == "MEMBRESIA_ACTUALIZADA"));
            var newSession = await SeedSession();
            Assert.True(await repository.IsSessionActiveAsync(op.UsuarioId, newSession));
            await service.ChangeMember(a.Id, op.UsuarioId, new(Roles.Consulta, [], true), actor, "real-role", default);
            Assert.False(await repository.IsSessionActiveAsync(op.UsuarioId, newSession));
            Assert.Equal(1, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "real-role" && e.Accion == "MEMBRESIA_ACTUALIZADA"));
            var roleSession = await SeedSession();
            await service.ChangeMember(a.Id, op.UsuarioId, new(Roles.Consulta, [], false), actor, "real-state", default);
            db.ChangeTracker.Clear();
            Assert.False(await repository.IsSessionActiveAsync(op.UsuarioId, roleSession));
            Assert.NotNull((await db.RefreshTokens.AsNoTracking().SingleAsync(r => r.SesionId == roleSession)).RevocadoUtc);
            Assert.Equal(1, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "real-state" && e.Accion == "MEMBRESIA_ACTUALIZADA"));
            // Simulate a pre-existing inconsistent account: do not bypass the existing repair path.
            var inconsistent = await db.Users.SingleAsync(u => u.Id == op.UsuarioId);
            inconsistent.Activo = true;
            inconsistent.SuspendidoPorOrganizacion = false;
            await db.SaveChangesAsync();
            var repairSession = await SeedSession();
            Assert.True(await repository.IsSessionActiveAsync(op.UsuarioId, repairSession));
            await service.ChangeMember(a.Id, op.UsuarioId, new(Roles.Consulta, [], false), actor, "repair-account", default);
            db.ChangeTracker.Clear();
            Assert.False((await db.Users.FindAsync(op.UsuarioId))!.Activo);
            Assert.True((await db.Users.FindAsync(op.UsuarioId))!.SuspendidoPorOrganizacion);
            Assert.NotNull((await db.RefreshTokens.AsNoTracking().SingleAsync(r => r.SesionId == repairSession)).RevocadoUtc);
            Assert.Equal(1, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "repair-account" && e.Accion == "USUARIO_SUSPENDIDO_POR_MEMBRESIA"));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "repair-account" && e.Accion == "MEMBRESIA_ACTUALIZADA"));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task EnterpriseOperations_PersistAndRollbackWithAuditAndTenantBoundaries()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("SQL aislado requerido."));
        var host = cs.DataSource.Trim().ToLowerInvariant();
        if (!(host is "localhost" or "." or "(local)" or "127.0.0.1" || host.StartsWith("localhost\\") || host.StartsWith(".\\")))
            throw new InvalidOperationException("Solo SQL local.");
        cs.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var db = new AuthDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var store = new ProtectedIdentityUserStore(db, new MfaSecretProtector(new EphemeralDataProtectionProvider()), new IdentityErrorDescriber());
            using var manager = new UserManager<Usuario>(store, Options.Create(new IdentityOptions()), new PasswordHasher<Usuario>(), [new UserValidator<Usuario>()], [new PasswordValidator<Usuario>()], new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), null!, NullLogger<UserManager<Usuario>>.Instance);
            var global = new Usuario
            {
                Id = Guid.NewGuid(),
                NombreCompleto = "Global",
                UserName = "global@example.test",
                Email = "global@example.test",
                EmailConfirmed = true
            };
            Assert.True((await manager.CreateAsync(global, "TestOnlyPassword123!")).Succeeded);
            Assert.True((await manager.AddToRoleAsync(global, Roles.AdministradorGlobal)).Succeeded);
            var actor = Actor(global.Id, Roles.AdministradorGlobal);
            var service = new OrganizacionesService(db, manager, Mock.Of<ISecurityEmailDelivery>(), NullLogger<OrganizacionesService>.Instance);
            var a = await service.Create(new(Company("A"), [New("a1@example.test"), New("a2@example.test")]), actor, "create-a", default);
            var b = await service.Create(new(Company("B"), [New("b1@example.test")]), actor, "create-b", default);
            Assert.Equal(2, a.Administradores.Count);
            Assert.Equal("NO_INDICA", (await db.Users.FindAsync(a.Administradores[0].UsuarioId))!.Sexo);
            Assert.Equal<DateOnly?>(new DateOnly(1990, 1, 1), (await db.Users.FindAsync(a.Administradores[0].UsuarioId))!.FechaNacimiento);
            Assert.Equal(2, await db.Membresias.CountAsync(m => m.OrganizacionId == a.Id));
            Assert.Equal(7, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "create-a" && e.ActorId == global.Id));
            Assert.Equal(2, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "create-a" && e.Accion == "ACTIVACION_ADMINISTRATIVA"));
            var firstAdmin = (await db.Users.FindAsync(a.Administradores[0].UsuarioId))!;
            Assert.True(firstAdmin.ActivacionAdministrativa);
            Assert.True(firstAdmin.CambioContrasenaPendiente);
            Assert.False(firstAdmin.EmailConfirmed);
            await Assert.ThrowsAsync<ConflictException>(() => service.Create(new(Company("Rollback"), [New("rollback@example.test"), New("a1@example.test")]), actor, "rollback", default));
            db.ChangeTracker.Clear();
            Assert.False(await db.Organizaciones.AnyAsync(o => o.Nombre == "Rollback"));
            Assert.False(await db.Users.AnyAsync(u => u.Email == "rollback@example.test"));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "rollback"));
            var existingDocument = (await db.Users.FindAsync(a.Administradores[0].UsuarioId))!.NumeroDocumento;
            var duplicate = New("duplicate@example.test");
            duplicate.DatosPersonales!.NumeroDocumento = existingDocument;
            await Assert.ThrowsAsync<ConflictException>(() => service.Create(new(Company("Duplicate document"), [New("duplicate-first@example.test"), duplicate]), actor, "duplicate-doc", default));
            db.ChangeTracker.Clear();
            Assert.False(await db.Users.AnyAsync(u => u.Email == "duplicate-first@example.test"));
            Assert.False(await db.Organizaciones.AnyAsync(o => o.Nombre == "Duplicate document"));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "duplicate-doc"));
            // Exercise the real Identity password flow and session revocation on isolated SQL.
            var auth = new AuthService(manager, new UsuarioRepository(manager), new RefreshTokenRepository(db), new JwtFunctions(Options.Create(new JwtOptions
            {
                Key = new string('k', 48),
                Issuer = "test",
                Audience = "test"
            })), db);
            var initial = await auth.LoginAsync(new LoginDto
            {
                Email = "a1@example.test",
                Password = "TestOnlyPassword123!"
            });
            Assert.True(initial.CambioContrasenaPendiente);
            Assert.Empty(initial.Roles);
            Assert.Null(initial.OrganizationId);
            var claims = new JwtSecurityTokenHandler().ReadJwtToken(initial.AccessToken).Claims;
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
            var sid = Guid.Parse(principal.FindFirst("sid")!.Value);
            var hostEnvironment = new Mock<IHostEnvironment>();
            hostEnvironment.SetupGet(x => x.EnvironmentName).Returns("Development");
            var controller = new PasswordController(manager, db, auth, new BrowserSessionTransport(hostEnvironment.Object, new ConfigurationBuilder().Build()))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = principal } }
            };
            var bad = await controller.Change(new("WrongPassword123!", "NewTestPassword123!", "NewTestPassword123!"));
            Assert.IsType<BadRequestObjectResult>(bad);
            Assert.True((await db.Users.FindAsync(a.Administradores[0].UsuarioId))!.CambioContrasenaPendiente);
            Assert.IsType<NoContentResult>(await controller.Change(new("TestOnlyPassword123!", "NewTestPassword123!", "NewTestPassword123!")));
            Assert.False(await auth.IsSessionActiveAsync(a.Administradores[0].UsuarioId, sid));
            Assert.True(await db.EventosAuditoria.AnyAsync(e => e.ActorId == a.Administradores[0].UsuarioId && e.Accion == "CONTRASENA_INICIAL_CAMBIADA"));
            var normal = await auth.LoginAsync(new LoginDto
            {
                Email = "a1@example.test",
                Password = "NewTestPassword123!"
            });
            Assert.False(normal.CambioContrasenaPendiente);
            Assert.Contains(Roles.AdministradorEmpresa, normal.Roles);
            Assert.Equal(a.Id, normal.OrganizationId);
            Assert.False((await db.Users.FindAsync(a.Administradores[0].UsuarioId))!.EmailConfirmed);
            var adminId = a.Administradores[0].UsuarioId;
            var adminActor = Actor(adminId, Roles.AdministradorEmpresa, a.Id);
            var op = await service.AddMember(a.Id, new(New("op@example.test"), Roles.Operador, [Permissions.ClientesRead]), adminActor, "create-op", default);
            var account = await db.Users.SingleAsync(u => u.Id == op.UsuarioId);
            Assert.False(account.EmailConfirmed);
            Assert.True(account.ActivacionAdministrativa);
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.EditAccount(a.Id, a.Administradores[1].UsuarioId, new("Intruso", null, "old"), adminActor, "deny", default));
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.ApplyBatch(new([new(a.Id, op.UsuarioId)], b.Id, null, "sin autorización"), adminActor, "deny-dest", default));
            await service.EditAccount(a.Id, op.UsuarioId, new("Operador actualizado", "123", account.ConcurrencyStamp!, new()
            {
                PrimerNombre = "Operador",
                PrimerApellido = "actualizado",
                PaisDocumento = account.PaisDocumento,
                TipoDocumento = account.TipoDocumento,
                NumeroDocumento = account.NumeroDocumento,
                Telefono = "123"
            }), adminActor, "edit-op", default);
            Assert.True(await db.EventosAuditoria.AnyAsync(e => e.ActorId == adminId && e.TransactionId == "edit-op"));
            db.ChangeTracker.Clear();
            Assert.Equal("Operador", (await db.Users.FindAsync(op.UsuarioId))!.PrimerNombre);
            Assert.Equal("actualizado", (await db.Users.FindAsync(op.UsuarioId))!.PrimerApellido);
            await Assert.ThrowsAsync<ConflictException>(() => service.EditAccess(a.Id, op.UsuarioId, new(new(Roles.Operador, [], true), Roles.Operador, "wrong", true), adminActor, "stale", default));
            await service.EditAccess(a.Id, op.UsuarioId, new(new(Roles.Operador, [Permissions.ClientesRead, Permissions.CobrosRead], true), Roles.Operador, Permissions.ClientesRead, true), adminActor, "edit-access", default);
            // A failed second selection must not leave the first membership assigned.
            await Assert.ThrowsAsync<NotFoundException>(() => service.ApplyBatch(new([new(a.Id, op.UsuarioId), new(a.Id, Guid.NewGuid())], b.Id, null, "rollback lote"), actor, "batch-failed", default));
            db.ChangeTracker.Clear();
            Assert.False(await db.Membresias.AnyAsync(m => m.UsuarioId == op.UsuarioId && m.OrganizacionId == b.Id));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "batch-failed"));
            Assert.Equal(new ResultadoLoteUsuariosDto(1, 0), await service.ApplyBatch(new([new(a.Id, op.UsuarioId)], b.Id, null, "asignar"), actor, "assign", default));
            Assert.Equal(2, await db.Membresias.CountAsync(m => m.UsuarioId == op.UsuarioId));
            var grouped = await service.UserList(new()
            {
                Busqueda = "op@example.test",
                AgruparUsuarios = true
            }, actor, default);
            var single = Assert.Single(grouped.Registros);
            Assert.Equal(1, grouped.TotalRegistros);
            Assert.Equal(a.Id, single.OrganizacionOrigenId);
            Assert.Equal(2, single.Membresias!.Length);
            var scoped = Assert.Single((await service.UserList(new()
            {
                Busqueda = "op@example.test",
                AgruparUsuarios = true
            }, adminActor, default)).Registros);
            Assert.Null(scoped.Membresias);
            Assert.Null(scoped.Version); // no cross-tenant exposure
            var row = (await service.UserList(new()
            {
                Busqueda = "op@example.test"
            }, actor, default)).Registros.First();
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.EditAccount(a.Id, op.UsuarioId, new("No", null, row.Version!), adminActor, "deny-shared", default));
            await service.ApplyBatch(new([new(a.Id, op.UsuarioId)], null, false, "retirar acceso"), adminActor, "disable-member", default);
            db.ChangeTracker.Clear();
            Assert.False((await db.Membresias.FindAsync(a.Id, op.UsuarioId))!.Activa);
            Assert.True((await db.Membresias.FindAsync(b.Id, op.UsuarioId))!.Activa);
            Assert.True((await db.Users.FindAsync(op.UsuarioId))!.Activo);
            // Repeating the same membership state must not revoke an otherwise valid session.
            var memberToken = new RefreshToken
            {
                UsuarioId = op.UsuarioId,
                OrganizacionId = b.Id,
                TokenHash = Guid.NewGuid().ToString("N"),
                SesionId = Guid.NewGuid(),
                ExpiraUtc = DateTimeOffset.UtcNow.AddHours(8)
            };
            db.RefreshTokens.Add(memberToken);
            await db.SaveChangesAsync();
            Assert.Equal(new ResultadoLoteUsuariosDto(0, 1), await service.ApplyBatch(new([new(a.Id, op.UsuarioId)], null, false, "sin cambio"), adminActor, "member-noop", default));
            db.ChangeTracker.Clear();
            Assert.Null((await db.RefreshTokens.FindAsync(memberToken.Id))!.RevocadoUtc);
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "member-noop"));
            // Cross-tenant authorization is checked even when the requested state already matches.
            await Assert.ThrowsAsync<NotFoundException>(() => service.ApplyBatch(new([new(b.Id, op.UsuarioId)], null, true, "sin autorización"), adminActor, "noop-cross-tenant", default));
            db.ChangeTracker.Clear();
            Assert.Equal(new ResultadoLoteUsuariosDto(1, 1), await service.ApplyBatch(new([new(a.Id, op.UsuarioId), new(b.Id, op.UsuarioId)], null, false, "ultimo acceso"), actor, "disable-last-member", default));
            db.ChangeTracker.Clear();
            var suspended = (await db.Users.FindAsync(op.UsuarioId))!;
            Assert.False(suspended.Activo);
            Assert.True(suspended.SuspendidoPorOrganizacion);
            await service.ApplyBatch(new([new(b.Id, op.UsuarioId)], null, true, "reactivar acceso"), actor, "enable-last-member", default);
            db.ChangeTracker.Clear();
            Assert.True((await db.Users.FindAsync(op.UsuarioId))!.Activo);
            Assert.True(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "disable-last-member" && e.Accion == "USUARIO_SUSPENDIDO_POR_MEMBRESIA"));
            await Assert.ThrowsAsync<ConflictException>(() => service.AccountState(new([b.Administradores[0].UsuarioId], false, "ultimo admin"), actor, "deny-last", default));
            await service.AccountState(new([op.UsuarioId], false, "desactivar cuenta"), actor, "disable-account", default);
            db.ChangeTracker.Clear();
            Assert.False((await db.Users.FindAsync(op.UsuarioId))!.Activo);
            Assert.Equal(2, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "disable-account" && e.ActorId == global.Id));
            // Mixed account states: count only real changes, retain the active account session and version.
            var activeId = a.Administradores[1].UsuarioId;
            var activeStamp = (await db.Users.FindAsync(activeId))!.ConcurrencyStamp;
            var accountToken = new RefreshToken
            {
                UsuarioId = activeId,
                OrganizacionId = a.Id,
                TokenHash = Guid.NewGuid().ToString("N"),
                SesionId = Guid.NewGuid(),
                ExpiraUtc = DateTimeOffset.UtcNow.AddHours(8)
            };
            db.RefreshTokens.Add(accountToken);
            await db.SaveChangesAsync();
            await Assert.ThrowsAsync<NotFoundException>(() => service.AccountState(new([op.UsuarioId, Guid.NewGuid()], true, "rollback"), actor, "account-rollback", default));
            db.ChangeTracker.Clear();
            Assert.False((await db.Users.FindAsync(op.UsuarioId))!.Activo);
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "account-rollback"));
            Assert.Equal(new ResultadoLoteUsuariosDto(1, 1), await service.AccountState(new([activeId, op.UsuarioId], true, "lote mixto"), actor, "account-mixed", default));
            db.ChangeTracker.Clear();
            Assert.True((await db.Users.FindAsync(op.UsuarioId))!.Activo);
            Assert.Equal(activeStamp, (await db.Users.FindAsync(activeId))!.ConcurrencyStamp);
            Assert.Null((await db.RefreshTokens.FindAsync(accountToken.Id))!.RevocadoUtc);
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "account-mixed" && e.EntidadId == activeId.ToString()));
            Assert.Equal(new ResultadoLoteUsuariosDto(0, 2), await service.AccountState(new([activeId, op.UsuarioId], true, "repetir"), actor, "account-noop", default));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "account-noop"));
            var inactive = await service.Create(new(Company("Initially inactive"), [New("inactive-admin@example.test"), New("inactive-admin2@example.test")], false), actor, "inactive-create", default);
            var inactiveId = inactive.Administradores[0].UsuarioId;
            var inactiveUser = (await db.Users.FindAsync(inactiveId))!;
            Assert.False(inactiveUser.Activo);
            Assert.True(inactiveUser.SuspendidoPorOrganizacion);
            Assert.Equal(new ResultadoLoteUsuariosDto(0, 1), await service.AccountState(new([inactiveId], true, "ya habilitada"), actor, "pending-noop", default));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "pending-noop"));
            Assert.Equal(new ResultadoLoteUsuariosDto(1, 0), await service.AccountState(new([inactiveId], false, "manual disable"), actor, "manual-disable-inactive", default));
            db.ChangeTracker.Clear();
            Assert.False((await db.Users.FindAsync(inactiveId))!.SuspendidoPorOrganizacion);
            var company = await db.Organizaciones.SingleAsync(o => o.Id == inactive.Id);
            await service.State(company.Id, new(true, "reactivar empresa", Convert.ToBase64String(company.RowVersion)), actor, "reactivate-inactive", default);
            db.ChangeTracker.Clear();
            Assert.False((await db.Users.FindAsync(inactiveId))!.Activo); // independent disable survives
            Assert.True((await db.Users.FindAsync(inactive.Administradores[1].UsuarioId))!.Activo);
            await service.AccountState(new([inactiveId], true, "habilitar explícitamente"), actor, "manual-enable", default);
            Assert.True((await db.Users.FindAsync(inactiveId))!.Activo);
            // Legacy inactive company without administrators can be repaired by Global only.
            var legacy = new OrqelithAuth.Modules.Organizaciones.Entities.Organizacion
            {
                Nombre = "Legacy without members",
                Activa = false
            };
            db.Organizaciones.Add(legacy);
            await db.SaveChangesAsync();
            var legacyVersion = Convert.ToBase64String(legacy.RowVersion);
            await Assert.ThrowsAsync<ConflictException>(() => service.State(legacy.Id, new(true, "reactivar", legacyVersion), actor, "legacy-denied", default));
            await Assert.ThrowsAsync<BusinessException>(() => service.AddMember(legacy.Id, new(New("legacy-op@example.test"), Roles.Operador, []), actor, "legacy-op-denied", default));
            var repair = await service.AddMember(legacy.Id, new(New("legacy-admin@example.test"), Roles.AdministradorEmpresa, []), actor, "legacy-repair", default);
            Assert.False((await db.Users.FindAsync(repair.UsuarioId))!.Activo);
            Assert.True((await db.Users.FindAsync(repair.UsuarioId))!.SuspendidoPorOrganizacion);
            await service.State(legacy.Id, new(true, "reactivar", legacyVersion), actor, "legacy-enabled", default);
            Assert.True((await db.Users.FindAsync(repair.UsuarioId))!.Activo);

        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
