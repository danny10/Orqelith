using Orqelith.Tests.Shared;
using OrqelithAuth.Modules.Password.Repository;
using OrqelithAuth.Modules.Password.Services;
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
    private static async Task<MembresiaSeleccionDto> SelectMember(AuthDbContext db, Guid org, Guid user)
    {
        var version = await db.Membresias.AsNoTracking().Where(m => m.OrganizacionId == org && m.UsuarioId == user)
            .Select(m => m.RowVersion).SingleOrDefaultAsync();
        return new(org, user, version ?? new byte[8]);
    }
    private static async Task<Dictionary<Guid, string>> SelectAccounts(AuthDbContext db, params Guid[] ids)
    {
        var versions = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.ConcurrencyStamp!);
        foreach (var id in ids)
            versions.TryAdd(id, "missing-account");
        return versions;
    }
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
Permissions.CobrosRead,
Permissions.PagosRead
}, Permissions.ConsultaAllowlist);
        Assert.All(Permissions.ConsultaAllowlist, p => Assert.EndsWith(".read", p));
    }
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task EditAccess_NoOpPreservesSessions_RealChangesAndAccountRepairRevoke()
    {
        var cs = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("SQL aislado requerido."), "OrqelithAuthTests_", SqlTestHost.LocalInstance);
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
            var modules = new Phase1TestServices(db, manager);
            var service = modules.Organizations;
            var a = await service.Create(new(Company("A"), [New("a1@example.test")]), actor, "create-a", default);
            var b = await service.Create(new(Company("B"), [New("b1@example.test")]), actor, "create-b", default);
            var adminA = Actor(a.Administradores[0].UsuarioId, Roles.AdministradorEmpresa, a.Id);
            var adminB = Actor(b.Administradores[0].UsuarioId, Roles.AdministradorEmpresa, b.Id);
            var op = await modules.Memberships.AddMember(a.Id, new(New("op@example.test"), Roles.Operador, [Permissions.CobrosCreate, Permissions.PagosRead]), adminA, "create-op", default);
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
            var originalVersion = (await SelectMember(db, a.Id, op.UsuarioId)).MembresiaVersion;
            var same = new CambiarMiembroDto(Roles.Operador, [Permissions.CobrosCreate, Permissions.PagosRead, Permissions.PagosRead], true, originalVersion);
            var edit = new EditarAccesoDto(same, Roles.Operador, original, true);
            // Authorization, optimistic comparison and grant validation still execute on a no-op.
            await Assert.ThrowsAsync<NotFoundException>(() => modules.Users.EditAccess(a.Id, op.UsuarioId, edit, adminB, "deny-noop", default));
            await Assert.ThrowsAsync<ConflictException>(() => modules.Users.EditAccess(a.Id, op.UsuarioId, new(same, Roles.Operador, "stale", true), actor, "stale-noop", default));
            await Assert.ThrowsAsync<BusinessException>(() => modules.Memberships.ChangeMember(a.Id, op.UsuarioId, new(Roles.Operador, [Permissions.UsuariosManage], true, originalVersion), actor, "invalid-noop", default));
            await modules.Users.EditAccess(a.Id, op.UsuarioId, edit, actor, "edit-noop", default);
            await modules.Memberships.ChangeMember(a.Id, op.UsuarioId, same, adminA, "direct-noop", default);
            Assert.True(await repository.IsSessionActiveAsync(op.UsuarioId, session));
            Assert.True(await repository.IsSessionActiveAsync(op.UsuarioId, secondSession));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "edit-noop" || e.TransactionId == "direct-noop"));
            Assert.Equal(original, (await db.Membresias.AsNoTracking().SingleAsync(m => m.OrganizacionId == a.Id && m.UsuarioId == op.UsuarioId)).Permisos);
            // Real grant change: preserve audit and revoke every session of the affected user.
            await modules.Users.EditAccess(a.Id, op.UsuarioId, new(new(Roles.Operador, [Permissions.PagosRead], true, originalVersion), Roles.Operador, original, true), actor, "real-grant", default);
            Assert.False(await repository.IsSessionActiveAsync(op.UsuarioId, session));
            Assert.False(await repository.IsSessionActiveAsync(op.UsuarioId, secondSession));
            Assert.Equal(1, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "real-grant" && e.Accion == "MEMBRESIA_ACTUALIZADA"));
            var changedMember = await db.Membresias.AsNoTracking().SingleAsync(m => m.OrganizacionId == a.Id && m.UsuarioId == op.UsuarioId);
            Assert.False(originalVersion!.SequenceEqual(changedMember.RowVersion));
            await Assert.ThrowsAsync<ConflictException>(() => modules.Memberships.ChangeMember(a.Id, op.UsuarioId, same, actor, "stale-direct", default));
            await Assert.ThrowsAsync<ConflictException>(() => modules.Users.EditAccess(a.Id, op.UsuarioId,
                new(new(Roles.Operador, [Permissions.PagosRead], true, originalVersion), changedMember.Rol, changedMember.Permisos, changedMember.Activa), actor, "stale-token", default));
            await Assert.ThrowsAsync<ConflictException>(() => modules.Users.ApplyBatch(new([new(a.Id, op.UsuarioId, originalVersion)], null, true, "stale selection"), actor, "stale-batch", default));
            await Assert.ThrowsAsync<BusinessException>(() => modules.Memberships.ChangeMember(a.Id, op.UsuarioId,
                new CambiarMiembroDto(Roles.Operador, [Permissions.CobrosCreate, Permissions.PagosRead, Permissions.PagosRead], true, null), actor, "missing-token", default));
            await Assert.ThrowsAsync<BusinessException>(() => modules.Users.ApplyBatch(new([new(a.Id, op.UsuarioId, originalVersion), new(a.Id, op.UsuarioId, changedMember.RowVersion)], null, true, "duplicate selection"), actor, "duplicate-token", default));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "stale-direct" || e.TransactionId == "stale-token" || e.TransactionId == "stale-batch" || e.TransactionId == "missing-token" || e.TransactionId == "duplicate-token"));
            var newSession = await SeedSession();
            Assert.True(await repository.IsSessionActiveAsync(op.UsuarioId, newSession));
            await modules.Memberships.ChangeMember(a.Id, op.UsuarioId, new(Roles.Consulta, [], true, (await SelectMember(db, a.Id, op.UsuarioId)).MembresiaVersion), actor, "real-role", default);
            Assert.False(await repository.IsSessionActiveAsync(op.UsuarioId, newSession));
            Assert.Equal(1, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "real-role" && e.Accion == "MEMBRESIA_ACTUALIZADA"));
            var roleSession = await SeedSession();
            await modules.Memberships.ChangeMember(a.Id, op.UsuarioId, new(Roles.Consulta, [], false, (await SelectMember(db, a.Id, op.UsuarioId)).MembresiaVersion), actor, "real-state", default);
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
            await modules.Memberships.ChangeMember(a.Id, op.UsuarioId, new(Roles.Consulta, [], false, (await SelectMember(db, a.Id, op.UsuarioId)).MembresiaVersion), actor, "repair-account", default);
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
        var cs = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("SQL aislado requerido."), "OrqelithAuthTests_", SqlTestHost.LocalInstance);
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
            var modules = new Phase1TestServices(db, manager);
            var service = modules.Organizations;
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
            var auth = new AuthService(manager, new UsuarioService(new UsuarioRepository(manager, db), manager), new RefreshTokenRepository(db), new JwtFunctions(Options.Create(new JwtOptions
            {
                Key = new string('k', 48),
                Issuer = "test",
                Audience = "test"
            })), new AuthRepository(db));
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
            var controller = new PasswordController(new PasswordService(manager, new PasswordRepository(db), auth), new BrowserSessionTransport(hostEnvironment.Object, new ConfigurationBuilder().Build()))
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
            var op = await modules.Memberships.AddMember(a.Id, new(New("op@example.test"), Roles.Operador, [Permissions.PagosRead]), adminActor, "create-op", default);
            var account = await db.Users.SingleAsync(u => u.Id == op.UsuarioId);
            Assert.False(account.EmailConfirmed);
            Assert.True(account.ActivacionAdministrativa);
            await Assert.ThrowsAsync<ForbiddenAppException>(() => modules.Users.EditAccount(a.Id, a.Administradores[1].UsuarioId, new EditarCuentaDto { NombreCompleto = "Intruso", Telefono = null, Version = "old" }, adminActor, "deny", default));
            await Assert.ThrowsAsync<ForbiddenAppException>(async () => await modules.Users.ApplyBatch(new([await SelectMember(db, a.Id, op.UsuarioId)], b.Id, null, "sin autorización"), adminActor, "deny-dest", default));
            await modules.Users.EditAccount(a.Id, op.UsuarioId, new EditarCuentaDto
            {
                NombreCompleto = "Operador actualizado",
                Telefono = "123",
                Version = account.ConcurrencyStamp!,
                DatosPersonales = new()
                {
                    PrimerNombre = "Operador",
                    PrimerApellido = "actualizado",
                    PaisDocumento = account.PaisDocumento,
                    TipoDocumento = account.TipoDocumento,
                    NumeroDocumento = account.NumeroDocumento,
                    Telefono = "123"
                }
            }, adminActor, "edit-op", default);
            Assert.True(await db.EventosAuditoria.AnyAsync(e => e.ActorId == adminId && e.TransactionId == "edit-op"));
            db.ChangeTracker.Clear();
            Assert.Equal("Operador", (await db.Users.FindAsync(op.UsuarioId))!.PrimerNombre);
            Assert.Equal("actualizado", (await db.Users.FindAsync(op.UsuarioId))!.PrimerApellido);
            await Assert.ThrowsAsync<ConflictException>(async () => await modules.Users.EditAccess(a.Id, op.UsuarioId, new(new(Roles.Operador, [], true, (await SelectMember(db, a.Id, op.UsuarioId)).MembresiaVersion), Roles.Operador, "wrong", true), adminActor, "stale", default));
            await modules.Users.EditAccess(a.Id, op.UsuarioId, new(new(Roles.Operador, [Permissions.PagosRead, Permissions.CobrosRead], true, (await SelectMember(db, a.Id, op.UsuarioId)).MembresiaVersion), Roles.Operador, Permissions.PagosRead, true), adminActor, "edit-access", default);
            // A failed second selection must not leave the first membership assigned.
            await Assert.ThrowsAsync<NotFoundException>(async () => await modules.Users.ApplyBatch(new([await SelectMember(db, a.Id, op.UsuarioId), await SelectMember(db, a.Id, Guid.NewGuid())], b.Id, null, "rollback lote"), actor, "batch-failed", default));
            db.ChangeTracker.Clear();
            Assert.False(await db.Membresias.AnyAsync(m => m.UsuarioId == op.UsuarioId && m.OrganizacionId == b.Id));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "batch-failed"));
            var secondOperator = await modules.Memberships.AddMember(a.Id,
                new(New("batch-second@example.test"), Roles.Operador, [Permissions.PagosRead]), adminActor, "create-second-batch", default);
            var selected = new[] { await SelectMember(db, a.Id, op.UsuarioId), await SelectMember(db, a.Id, secondOperator.UsuarioId) };
            Assert.Equal(new ResultadoLoteUsuariosDto(2, 0), await modules.Users.ApplyBatch(new(selected, b.Id, null, "asignar"), actor, "assign", default));
            Assert.Equal(2, await db.Membresias.CountAsync(m => m.UsuarioId == op.UsuarioId));
            Assert.Equal(2, await db.Membresias.CountAsync(m => m.UsuarioId == secondOperator.UsuarioId));
            Assert.Equal(2, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "assign" && e.Accion == "MEMBRESIA_ASIGNADA"));
            var grouped = await modules.Users.UserList(new()
            {
                Busqueda = "op@example.test",
                AgruparUsuarios = true
            }, actor, default);
            var single = Assert.Single(grouped.Registros);
            Assert.Equal(1, grouped.TotalRegistros);
            Assert.Equal(a.Id, single.OrganizacionOrigenId);
            Assert.Equal(2, single.Membresias!.Length);
            var scoped = Assert.Single((await modules.Users.UserList(new()
            {
                Busqueda = "op@example.test",
                AgruparUsuarios = true
            }, adminActor, default)).Registros);
            Assert.Null(scoped.Membresias);
            Assert.Null(scoped.Version); // no cross-tenant exposure
            var row = (await modules.Users.UserList(new()
            {
                Busqueda = "op@example.test"
            }, actor, default)).Registros.First();
            await Assert.ThrowsAsync<ForbiddenAppException>(() => modules.Users.EditAccount(a.Id, op.UsuarioId, new EditarCuentaDto { NombreCompleto = "No", Telefono = null, Version = row.Version! }, adminActor, "deny-shared", default));
            await modules.Users.ApplyBatch(new([await SelectMember(db, a.Id, op.UsuarioId)], null, false, "retirar acceso"), adminActor, "disable-member", default);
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
            Assert.Equal(new ResultadoLoteUsuariosDto(0, 1), await modules.Users.ApplyBatch(new([await SelectMember(db, a.Id, op.UsuarioId)], null, false, "sin cambio"), adminActor, "member-noop", default));
            db.ChangeTracker.Clear();
            Assert.Null((await db.RefreshTokens.FindAsync(memberToken.Id))!.RevocadoUtc);
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "member-noop"));
            // Cross-tenant authorization is checked even when the requested state already matches.
            await Assert.ThrowsAsync<NotFoundException>(async () => await modules.Users.ApplyBatch(new([await SelectMember(db, b.Id, op.UsuarioId)], null, true, "sin autorización"), adminActor, "noop-cross-tenant", default));
            db.ChangeTracker.Clear();
            Assert.Equal(new ResultadoLoteUsuariosDto(1, 1), await modules.Users.ApplyBatch(new([await SelectMember(db, a.Id, op.UsuarioId), await SelectMember(db, b.Id, op.UsuarioId)], null, false, "ultimo acceso"), actor, "disable-last-member", default));
            db.ChangeTracker.Clear();
            var suspended = (await db.Users.FindAsync(op.UsuarioId))!;
            Assert.False(suspended.Activo);
            Assert.True(suspended.SuspendidoPorOrganizacion);
            await modules.Users.ApplyBatch(new([await SelectMember(db, b.Id, op.UsuarioId)], null, true, "reactivar acceso"), actor, "enable-last-member", default);
            db.ChangeTracker.Clear();
            Assert.True((await db.Users.FindAsync(op.UsuarioId))!.Activo);
            Assert.True(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "disable-last-member" && e.Accion == "USUARIO_SUSPENDIDO_POR_MEMBRESIA"));
            await Assert.ThrowsAsync<ConflictException>(async () => await modules.Users.AccountState(new([b.Administradores[0].UsuarioId], false, "ultimo admin", await SelectAccounts(db, b.Administradores[0].UsuarioId)), actor, "deny-last", default));
            db.ChangeTracker.Clear();
            var bothAdmins = a.Administradores.Select(admin => admin.UsuarioId).ToArray();
            var bothMemberships = new List<MembresiaSeleccionDto>();
            foreach (var id in bothAdmins)
                bothMemberships.Add(await SelectMember(db, a.Id, id));
            await Assert.ThrowsAsync<ConflictException>(() => modules.Users.ApplyBatch(
                new(bothMemberships.ToArray(), null, false, "retirar todos"), actor, "deny-all-memberships", default));
            db.ChangeTracker.Clear();
            Assert.Equal(bothAdmins.Length, await db.Membresias.CountAsync(m => m.OrganizacionId == a.Id && bothAdmins.Contains(m.UsuarioId) && m.Activa));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "deny-all-memberships"));
            await Assert.ThrowsAsync<ConflictException>(async () => await modules.Users.AccountState(
                new(bothAdmins, false, "retirar todos", await SelectAccounts(db, bothAdmins)), actor, "deny-all-admins", default));
            db.ChangeTracker.Clear();
            Assert.Equal(bothAdmins.Length, await db.Users.CountAsync(u => bothAdmins.Contains(u.Id) && u.Activo));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "deny-all-admins"));
            var oldAccountVersions = await SelectAccounts(db, op.UsuarioId);
            await modules.Users.AccountState(new([op.UsuarioId], false, "desactivar cuenta", await SelectAccounts(db, op.UsuarioId)), actor, "disable-account", default);
            await Assert.ThrowsAsync<ConflictException>(() => modules.Users.AccountState(new([op.UsuarioId], true, "stale account", oldAccountVersions), actor, "stale-account", default));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "stale-account"));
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
            var missingAccount = Guid.NewGuid();
            await Assert.ThrowsAsync<NotFoundException>(async () => await modules.Users.AccountState(new([op.UsuarioId, missingAccount], true, "rollback", await SelectAccounts(db, op.UsuarioId, missingAccount)), actor, "account-rollback", default));
            db.ChangeTracker.Clear();
            Assert.False((await db.Users.FindAsync(op.UsuarioId))!.Activo);
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "account-rollback"));
            Assert.Equal(new ResultadoLoteUsuariosDto(1, 1), await modules.Users.AccountState(new([activeId, op.UsuarioId], true, "lote mixto", await SelectAccounts(db, activeId, op.UsuarioId)), actor, "account-mixed", default));
            db.ChangeTracker.Clear();
            Assert.True((await db.Users.FindAsync(op.UsuarioId))!.Activo);
            Assert.Equal(activeStamp, (await db.Users.FindAsync(activeId))!.ConcurrencyStamp);
            Assert.Null((await db.RefreshTokens.FindAsync(accountToken.Id))!.RevocadoUtc);
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "account-mixed" && e.EntidadId == activeId.ToString()));
            Assert.Equal(new ResultadoLoteUsuariosDto(0, 2), await modules.Users.AccountState(new([activeId, op.UsuarioId], true, "repetir", await SelectAccounts(db, activeId, op.UsuarioId)), actor, "account-noop", default));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "account-noop"));
            var inactive = await service.Create(new(Company("Initially inactive"), [New("inactive-admin@example.test"), New("inactive-admin2@example.test")], false), actor, "inactive-create", default);
            var inactiveId = inactive.Administradores[0].UsuarioId;
            var inactiveUser = (await db.Users.FindAsync(inactiveId))!;
            Assert.False(inactiveUser.Activo);
            Assert.True(inactiveUser.SuspendidoPorOrganizacion);
            Assert.Equal(new ResultadoLoteUsuariosDto(0, 1), await modules.Users.AccountState(new([inactiveId], true, "ya habilitada", await SelectAccounts(db, inactiveId)), actor, "pending-noop", default));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.TransactionId == "pending-noop"));
            Assert.Equal(new ResultadoLoteUsuariosDto(1, 0), await modules.Users.AccountState(new([inactiveId], false, "manual disable", await SelectAccounts(db, inactiveId)), actor, "manual-disable-inactive", default));
            db.ChangeTracker.Clear();
            Assert.False((await db.Users.FindAsync(inactiveId))!.SuspendidoPorOrganizacion);
            var company = await db.Organizaciones.SingleAsync(o => o.Id == inactive.Id);
            await service.State(company.Id, new(true, "reactivar empresa", Convert.ToBase64String(company.RowVersion)), actor, "reactivate-inactive", default);
            db.ChangeTracker.Clear();
            Assert.False((await db.Users.FindAsync(inactiveId))!.Activo); // independent disable survives
            Assert.True((await db.Users.FindAsync(inactive.Administradores[1].UsuarioId))!.Activo);
            await modules.Users.AccountState(new([inactiveId], true, "habilitar explícitamente", await SelectAccounts(db, inactiveId)), actor, "manual-enable", default);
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
            await Assert.ThrowsAsync<BusinessException>(() => modules.Memberships.AddMember(legacy.Id, new(New("legacy-op@example.test"), Roles.Operador, []), actor, "legacy-op-denied", default));
            var repair = await modules.Memberships.AddMember(legacy.Id, new(New("legacy-admin@example.test"), Roles.AdministradorEmpresa, []), actor, "legacy-repair", default);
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
