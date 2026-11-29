using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Organizaciones.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerOrganizationSuspensionTests
{
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task Suspension_RevokesAffectedSessionsAndPreservesOtherTenantAndIndividualState()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("Falta SQL de prueba."));
        var host = cs.DataSource.Trim().ToLowerInvariant();
        if (!(host is "localhost" or "." or "(local)" or "127.0.0.1" || host.StartsWith("localhost\\") || host.StartsWith(".\\")))
            throw new InvalidOperationException("Solo SQL local.");
        cs.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var db = new AuthDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var a = new Organizacion
            {
                Nombre = "A",
                NumeroIdentificacion = "123"
            };
            var b = new Organizacion { Nombre = "B" };
            Usuario User(string name, bool active = true) => new()
            {
                Id = Guid.NewGuid(),
                NombreCompleto = name,
                UserName = name,
                NormalizedUserName = name.ToUpperInvariant(),
                Email = name + "@example.test",
                NormalizedEmail = name.ToUpperInvariant() + "@EXAMPLE.TEST",
                Activo = active
            };
            var global = User("global");
            var admin = User("admin");
            var op = User("operator");
            var disabled = User("disabled", false);
            var adminB = User("admin-b");
            db.AddRange(a, b, global, admin, op, disabled, adminB);
            var globalRole = await db.Roles.SingleAsync(r => r.NormalizedName == "ADMINISTRADORGLOBAL");
            db.UserRoles.Add(new IdentityUserRole<Guid>
            {
                UserId = global.Id,
                RoleId = globalRole.Id
            });
            db.Membresias.AddRange(new Membresia
            {
                OrganizacionId = a.Id,
                UsuarioId = admin.Id,
                Rol = Roles.AdministradorEmpresa
            }, new Membresia
            {
                OrganizacionId = a.Id,
                UsuarioId = op.Id,
                Rol = Roles.Operador
            }, new Membresia
            {
                OrganizacionId = b.Id,
                UsuarioId = op.Id,
                Rol = Roles.Operador
            }, new Membresia
            {
                OrganizacionId = a.Id,
                UsuarioId = disabled.Id,
                Rol = Roles.Operador
            }, new Membresia
            {
                OrganizacionId = b.Id,
                UsuarioId = adminB.Id,
                Rol = Roles.AdministradorEmpresa
            });
            var now = DateTimeOffset.UtcNow;
            RefreshToken Token(Usuario u, Guid? org) => new()
            {
                UsuarioId = u.Id,
                OrganizacionId = org,
                SesionId = Guid.NewGuid(),
                ContextoId = Guid.NewGuid(),
                TokenHash = Guid.NewGuid().ToString("N"),
                InicioSesionUtc = now,
                UltimaActividadUtc = now,
                ExpiraUtc = now.AddHours(8)
            };
            var ta = Token(op, a.Id);
            var tb = Token(op, b.Id);
            var tAdmin = Token(admin, null);
            var tGlobal = Token(global, null);
            db.RefreshTokens.AddRange(ta, tb, tAdmin, tGlobal);
            await db.SaveChangesAsync();
            ClaimsPrincipal Actor(Usuario u, string role, Guid? org = null)
            {
                var claims = new List<Claim>{
new(ClaimTypes.NameIdentifier,u.Id.ToString()),
new(ClaimTypes.Role,role),
new("amr","mfa")
};
                if (org.HasValue)
                    claims.Add(new("org_id", org.Value.ToString()));
                return new(new ClaimsIdentity(claims, "test"));
            }
            var store = Mock.Of<IUserStore<Usuario>>();
            using var manager = new UserManager<Usuario>(store, null!, null!, null!, null!, null!, null!, null!, null!);
            var service = new OrganizacionesService(db, manager, Mock.Of<ISecurityEmailDelivery>(), NullLogger<OrganizacionesService>.Instance);
            var actor = Actor(global, Roles.AdministradorGlobal);
            var view = await service.Detail(a.Id, Actor(op, Roles.Operador, a.Id), default);
            Assert.False(view.PuedeEditar);
            Assert.IsType<OrganizacionPublicaDto>(view.Datos);
            await Assert.ThrowsAsync<NotFoundException>(() => service.Detail(b.Id, Actor(op, Roles.Operador, a.Id), default));
            var opActor = Actor(op, Roles.Operador, a.Id);
            var adminActor = Actor(admin, Roles.AdministradorEmpresa, a.Id);
            var version = Convert.ToBase64String(a.RowVersion);
            var attempted = new ActualizarOrganizacionDto(new DatosOrganizacionDto { Nombre = "Intruso" }, version);
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.Update(a.Id, attempted, opActor, "test", default));
            await Assert.ThrowsAsync<NotFoundException>(() => service.Update(b.Id, attempted, adminActor, "test", default));
            await Assert.ThrowsAsync<NotFoundException>(() => service.Detail(b.Id, adminActor, default));
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.AuthorizeAudit(a.Id, opActor, default));
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.AuthorizeAudit(b.Id, adminActor, default));
            Assert.Equal("A", a.Nombre);
            Assert.Equal("B", b.Nombre);
            var state = await service.State(a.Id, new(false, "test suspension", version), actor, "test", default);
            Assert.Equal(2, state.SesionesRevocadas);
            db.ChangeTracker.Clear();
            Assert.NotNull((await db.RefreshTokens.FindAsync(ta.Id))!.RevocadoUtc);
            Assert.Null((await db.RefreshTokens.FindAsync(tb.Id))!.RevocadoUtc);
            Assert.NotNull((await db.RefreshTokens.FindAsync(tAdmin.Id))!.RevocadoUtc);
            Assert.Null((await db.RefreshTokens.FindAsync(tGlobal.Id))!.RevocadoUtc);
            var suspended = (await db.Users.FindAsync(admin.Id))!;
            Assert.False(suspended.Activo);
            Assert.True(suspended.SuspendidoPorOrganizacion);
            Assert.True((await db.Users.FindAsync(op.Id))!.Activo);
            Assert.False((await db.Users.FindAsync(disabled.Id))!.Activo);
            Assert.False((await db.Users.FindAsync(disabled.Id))!.SuspendidoPorOrganizacion);
            var current = await db.Organizaciones.SingleAsync(o => o.Id == a.Id);
            await Assert.ThrowsAsync<ConflictException>(() => service.State(a.Id, new(true, "stale", version), actor, "test", default));
            await service.State(a.Id, new(true, "reactivate", Convert.ToBase64String(current.RowVersion)), actor, "test", default);
            db.ChangeTracker.Clear();
            Assert.NotNull((await db.RefreshTokens.FindAsync(ta.Id))!.RevocadoUtc);
            Assert.Equal(2, await db.EventosAuditoria.CountAsync(e => e.OrganizacionId == a.Id && e.Entidad == "Organizacion"));
            Assert.True((await db.Users.FindAsync(admin.Id))!.Activo);
            Assert.False((await db.Users.FindAsync(admin.Id))!.SuspendidoPorOrganizacion);
            Assert.False((await db.Users.FindAsync(disabled.Id))!.Activo);
            // Atomic multi-company impact and state; duplicate/missing/stale selections never persist.
            db.ChangeTracker.Clear();
            var both = await db.Organizaciones.OrderBy(o => o.Nombre).ToListAsync();
            var selections = both.Select(o => new OrganizacionSeleccionDto(o.Id, Convert.ToBase64String(o.RowVersion))).ToArray();
            var batch = new LoteOrganizacionesDto(selections, false, "suspensión múltiple");
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.PreviewState(batch, adminActor, default));
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.BatchState(batch, opActor, "denied", default));
            await Assert.ThrowsAsync<BusinessException>(() => service.BatchState(new(new[]{
selections[0],
selections[0]
}, false, "duplicado"), actor, "duplicate", default));
            await Assert.ThrowsAsync<ConflictException>(() => service.BatchState(new(new[]{
selections[0],
new OrganizacionSeleccionDto(b.Id,Convert.ToBase64String(new byte[8]))
}, false, "stale"), actor, "stale-batch", default));
            db.ChangeTracker.Clear();
            Assert.Equal(2, await db.Organizaciones.CountAsync(o => o.Activa));
            var preview = await service.PreviewState(batch, actor, default);
            Assert.Equal(2, preview.Organizaciones);
            Assert.Equal(4, preview.UsuariosAfectados);
            Assert.Equal(3, preview.CuentasDesactivadas);
            Assert.Equal(0, preview.CuentasConAcceso);
            Assert.Equal(2, await db.Organizaciones.CountAsync(o => o.Activa));
            var committed = await service.BatchState(batch, actor, "multi-disable", default);
            Assert.Equal(preview, committed.Impacto);
            db.ChangeTracker.Clear();
            Assert.Equal(0, await db.Organizaciones.CountAsync(o => o.Activa));
            Assert.True((await db.Users.FindAsync(global.Id))!.Activo);
            Assert.False((await db.Users.FindAsync(op.Id))!.Activo);
            Assert.True((await db.Users.FindAsync(op.Id))!.SuspendidoPorOrganizacion);
            Assert.NotNull((await db.RefreshTokens.FindAsync(tb.Id))!.RevocadoUtc);
            Assert.Equal(2, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "multi-disable" && e.Entidad == "Organizacion" && e.ActorId == global.Id));
            Assert.Equal(4, await db.EventosAuditoria.CountAsync(e => e.TransactionId == "multi-disable" && e.Entidad == "Usuario"));
            var rows = await service.UserList(new()
            {
                Activa = false
            }, actor, default);
            Assert.All(rows.Registros, r => Assert.False(r.OrganizacionActiva));
            Assert.All(rows.Registros, r => Assert.True(r.Activa)); // independent memberships were not overwritten
            // Restore only A: shared operator can access A, B-only administrator remains suspended.
            var newA = await db.Organizaciones.SingleAsync(o => o.Id == a.Id);
            await service.State(a.Id, new(true, "restaurar A", Convert.ToBase64String(newA.RowVersion)), actor, "enable-a", default);
            db.ChangeTracker.Clear();
            Assert.True((await db.Users.FindAsync(op.Id))!.Activo);
            Assert.False((await db.Users.FindAsync(adminB.Id))!.Activo);
            Assert.False((await db.Users.FindAsync(disabled.Id))!.Activo);
            var newB = await db.Organizaciones.SingleAsync(o => o.Id == b.Id);
            await service.State(b.Id, new(true, "restaurar B", Convert.ToBase64String(newB.RowVersion)), actor, "enable-b", default);
            db.ChangeTracker.Clear();
            Assert.True((await db.Users.FindAsync(adminB.Id))!.Activo);
            Assert.False((await db.Users.FindAsync(disabled.Id))!.Activo);
            Assert.NotNull((await db.RefreshTokens.FindAsync(tb.Id))!.RevocadoUtc); // never restore revoked tokens

            // The global exact-ID lookup is bounded, authorized and independent of the UI page.
            var selectedPage = await service.List(new()
            {
                Ids = [b.Id],
                TamanoPagina = 100
            }, actor, default);
            Assert.Equal(1, selectedPage.TotalRegistros);
            Assert.Equal(b.Id, Assert.Single(selectedPage.Registros).Id);
            Assert.Equal(2, selectedPage.Resumen.Total);
            Assert.True(Assert.Single(selectedPage.Registros).Activa);
            Assert.Equal(0, (await service.List(new()
            {
                Ids = [Guid.NewGuid()]
            }, actor, default)).TotalRegistros);
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.List(new() { Ids = [b.Id] }, adminActor, default));
            var withoutMfa = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, global.Id.ToString()),
                new Claim(ClaimTypes.Role, Roles.AdministradorGlobal)
            }, "test"));
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.List(new() { Ids = [b.Id] }, withoutMfa, default));
            foreach (var invalidIds in new Guid[][] { [], [Guid.Empty], [b.Id, b.Id], Enumerable.Range(0, 101).Select(_ => Guid.NewGuid()).ToArray() })
                await Assert.ThrowsAsync<BusinessException>(() => service.List(new() { Ids = invalidIds }, actor, default));

            // A preview may return 409 even when the state/version has not changed.
            // An inactive organization without a viable administrator cannot be reactivated.
            var empty = new Organizacion { Nombre = "Sin administrador", Activa = false };
            db.Organizaciones.Add(empty);
            await db.SaveChangesAsync();
            var emptyVersion = Convert.ToBase64String(empty.RowVersion);
            var activateEmpty = new LoteOrganizacionesDto([new(empty.Id, emptyVersion)], true, "reactivación bloqueada");
            var previewConflict = await Assert.ThrowsAsync<ConflictException>(() => service.PreviewState(activateEmpty, actor, default));
            Assert.Contains("administrador", previewConflict.Message);
            await Assert.ThrowsAsync<ConflictException>(() => service.BatchState(activateEmpty, actor, "blocked-enable", default));
            db.ChangeTracker.Clear();
            var emptyPage = await service.List(new()
            {
                Ids = [empty.Id]
            }, actor, default);
            Assert.False(Assert.Single(emptyPage.Registros).Activa);
            Assert.Equal(emptyVersion, Convert.ToBase64String(Assert.Single(emptyPage.Registros).RowVersion));
            Assert.False(await db.EventosAuditoria.AnyAsync(e => e.OrganizacionId == empty.Id));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
