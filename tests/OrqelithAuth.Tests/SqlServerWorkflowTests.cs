using Orqelith.Tests.Shared;
using OrqelithAuth.Modules.Modulos.Repository;
using OrqelithAuth.Modules.Flujos.Repository;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Flujos.Dto;
using OrqelithAuth.Modules.Flujos.Services;
using OrqelithAuth.Modules.Modulos.Services;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerWorkflowTests
{
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task Workflow_PreservesSnapshot_Idempotency_Separation_Tenant_AndAudit()
    {
        var cs = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("Falta conexión de prueba"), "OrqelithAuthTests_", SqlTestHost.LocalInstance);
        var opts = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var db = new AuthDbContext(opts);
        try
        {
            await db.Database.MigrateAsync();
            Assert.False(db.Database.HasPendingModelChanges());
            var a = new Organizacion { Nombre = "A" };
            var b = new Organizacion { Nombre = "B" };
            Usuario U(string code) => new()
            {
                Id = Guid.NewGuid(),
                NombreCompleto = code,
                UserName = code,
                NormalizedUserName = code,
                Activo = true,
                EmailConfirmed = true
            };
            var requester = U("REQUESTER");
            var reviewer = U("REVIEWER");
            var reviewer2 = U("REVIEWER2");
            var other = U("OTHER");
            db.Organizaciones.AddRange(a, b);
            db.Users.AddRange(requester, reviewer, reviewer2, other);
            var m1 = new Membresia
            {
                OrganizacionId = a.Id,
                UsuarioId = reviewer.Id,
                Rol = Roles.Operador,
                Permisos = Permissions.FlujosResolver
            };
            db.Membresias.AddRange(new Membresia
            {
                OrganizacionId = a.Id,
                UsuarioId = requester.Id,
                Rol = Roles.Operador,
                Permisos = Permissions.FlujosSolicitar
            }, m1,
                new Membresia
                {
                    OrganizacionId = a.Id,
                    UsuarioId = reviewer2.Id,
                    Rol = Roles.Operador,
                    Permisos = Permissions.FlujosResolver
                },
                new Membresia
                {
                    OrganizacionId = b.Id,
                    UsuarioId = other.Id,
                    Rol = Roles.Operador,
                    Permisos = Permissions.FlujosResolver
                });
            await db.SaveChangesAsync();
            var s = new FlujosService(new FlujosRepository(db));
            var ctx = Guid.NewGuid();
            var ct = CancellationToken.None;
            GuardarReglaDto Rule(Guid who, Guid? version = null, string name = "Aprobación administrativa", bool active = true, Guid? second = null) => new()
            {
                OrganizacionId = a.Id,
                ContextoId = ctx,
                Codigo = "TEST",
                Nombre = name,
                ResponsableId = who,
                Activa = active,
                Version = version,
                Motivo = "Configuración de prueba",
                SegundoResponsableId = second
            };
            await Assert.ThrowsAsync<ConflictException>(() => s.Guardar(a.Id, requester.Id, Rule(other.Id), "t", ct));
            var rule = await s.Guardar(a.Id, requester.Id, Rule(reviewer.Id), "t", ct);
            Assert.Empty((await s.Reglas(b.Id, ctx, 1, true, ct)).Items);
            Assert.Equal(2, (await s.Responsables(a.Id, ctx, 1, ct)).Items.Count);
            var reviewerPage = await s.Responsables(a.Id, ctx, 1, ct, 10);
            Assert.Equal(10, reviewerPage.TamanoPagina);
            Assert.Equal(2, reviewerPage.TotalRegistros);
            Assert.Equal(1, reviewerPage.TotalPaginas);
            Assert.Empty((await s.Responsables(a.Id, ctx, 2, ct, 10)).Items);
            Assert.Equal(1, (await s.Responsables(b.Id, ctx, 1, ct, 10)).TotalRegistros);
            await Assert.ThrowsAsync<BusinessException>(() => s.Responsables(a.Id, ctx, 1, ct, 11));
            var create = new CrearSolicitudDto(a.Id, ctx, Guid.NewGuid(), rule.Codigo, rule.Version, "Solicitud administrativa", "Motivo de prueba");
            await Assert.ThrowsAsync<ConflictException>(() => s.Crear(a.Id, reviewer.Id, create, "t", ct));
            var req = await s.Crear(a.Id, requester.Id, create, "t", ct);
            var config = new ModuleConfiguration(new ModuleConfigurationRepository(db));
            Assert.True((await s.Reglas(a.Id, ctx, 1, true, ct)).AdmiteSolicitudes == true);
            await config.SetAsync(a.Id, requester.Id, BusinessModules.Flujos, new(a.Id, ctx, false, null, "Pausa de solicitudes"), "pause", ct);
            Assert.Equal<bool?>(false, (await s.Reglas(a.Id, ctx, 1, true, ct)).AdmiteSolicitudes);
            Assert.True((await s.Reglas(b.Id, ctx, 1, true, ct)).AdmiteSolicitudes == true);
            await Assert.ThrowsAsync<ConflictException>(() => s.Crear(a.Id, requester.Id, create with { Id = Guid.NewGuid() }, "paused", ct));
            Assert.Equal(req.Id, (await s.Crear(a.Id, requester.Id, create, "retry", ct)).Id);
            await Assert.ThrowsAsync<ConflictException>(() => s.Crear(a.Id, requester.Id, create with { Titulo = "Distinto" }, "t", ct));
            Assert.Empty((await s.Solicitudes(a.Id, ctx, reviewer2.Id, false, 1, ct)).Items);
            Assert.Single((await s.Solicitudes(a.Id, ctx, reviewer.Id, false, 1, ct)).Items);
            Assert.Empty((await s.Solicitudes(b.Id, ctx, other.Id, true, 1, ct)).Items);
            var changed = await s.Guardar(a.Id, requester.Id, Rule(reviewer2.Id, rule.Version, "Nueva versión"), "t", ct);
            Assert.Equal(rule.Version, (await s.Solicitudes(a.Id, ctx, requester.Id, false, 1, ct)).Items.Single().ReglaVersion);
            await Assert.ThrowsAsync<ConflictException>(() => s.Crear(a.Id, requester.Id, create with { Id = Guid.NewGuid() }, "t", ct));
            ResolverSolicitudDto Decision(Guid version, string action, Guid? next = null) => new(a.Id, ctx, version, action, "Motivo decisión", next);
            await Assert.ThrowsAsync<ForbiddenAppException>(() => s.Resolver(a.Id, requester.Id, req.Id, Decision(req.Version, "aprobar"), true, "t", ct));
            await Assert.ThrowsAsync<NotFoundException>(() => s.Resolver(b.Id, other.Id, req.Id, Decision(req.Version, "aprobar") with { OrganizacionId = b.Id }, true, "t", ct));
            m1.Permisos = "";
            await db.SaveChangesAsync();
            await Assert.ThrowsAsync<ConflictException>(() => s.Resolver(a.Id, reviewer.Id, req.Id, Decision(req.Version, "aprobar"), false, "t", ct));
            var assigned = await s.Resolver(a.Id, requester.Id, req.Id, Decision(req.Version, "reasignar", reviewer2.Id), true, "t", ct);
            await Assert.ThrowsAsync<ConflictException>(() => s.Resolver(a.Id, reviewer2.Id, req.Id, Decision(req.Version, "aprobar"), false, "t", ct));
            var approved = await s.Resolver(a.Id, reviewer2.Id, req.Id, Decision(assigned.Version, "aprobar"), false, "t", ct);
            Assert.Equal("aprobada", approved.Estado);
            Assert.Equal(reviewer2.Id, approved.ResueltaPor);
            await Assert.ThrowsAsync<ConflictException>(() => s.Resolver(a.Id, reviewer2.Id, req.Id, Decision(approved.Version, "rechazar"), false, "t", ct));
            var paused = (await config.ReadAsync(a.Id, ct))[BusinessModules.Flujos];
            await config.SetAsync(a.Id, requester.Id, BusinessModules.Flujos, new(a.Id, ctx, true, paused.Version, "Reanudar solicitudes"), "resume", ct);
            Assert.True((await s.Reglas(a.Id, ctx, 1, true, ct)).AdmiteSolicitudes == true);
            var pending = await s.Crear(a.Id, requester.Id, create with
            {
                Id = Guid.NewGuid(),
                ReglaVersion = changed.Version
            }, "t", ct);
            var cancelled = await s.Resolver(a.Id, requester.Id, pending.Id, Decision(pending.Version, "cancelar"), false, "t", ct);
            Assert.Equal("cancelada", cancelled.Estado);
            Assert.Equal(2, await db.EventosAuditoria.CountAsync(x => x.OrganizacionId == a.Id && x.Accion == "flujo.solicitud.creada"));
            Assert.Equal(1, await db.EventosAuditoria.CountAsync(x => x.OrganizacionId == a.Id && x.Accion == "flujo.solicitud.aprobar"));

            // A second stage is optional; earlier single-stage requests keep their behavior.
            m1.Permisos = Permissions.FlujosResolver;
            await db.SaveChangesAsync();
            var twoStageRule = Rule(reviewer.Id, changed.Version, "Dos etapas", second: reviewer2.Id);
            await Assert.ThrowsAsync<ConflictException>(() => s.Guardar(a.Id, requester.Id, Rule(reviewer.Id, changed.Version, "Dos etapas", second: reviewer.Id), "two", ct));
            await Assert.ThrowsAsync<ConflictException>(() => s.Guardar(a.Id, requester.Id, Rule(reviewer.Id, changed.Version, "Dos etapas", second: other.Id), "two", ct));
            var two = await s.Guardar(a.Id, requester.Id, twoStageRule, "two", ct);
            Assert.Equal<Guid?>(reviewer2.Id, two.SegundoResponsableId);
            var input = create with
            {
                Id = Guid.NewGuid(),
                ReglaVersion = two.Version
            };
            await Assert.ThrowsAsync<ConflictException>(() => s.Crear(a.Id, reviewer2.Id, input, "two", ct));
            var staged = await s.Crear(a.Id, requester.Id, input, "two", ct);
            Assert.Equal<Guid?>(reviewer2.Id, staged.SiguienteResponsableId);
            await Assert.ThrowsAsync<NotFoundException>(() => s.Resolver(a.Id, reviewer2.Id, staged.Id, Decision(staged.Version, "aprobar"), false, "two", ct));
            await Assert.ThrowsAsync<BusinessException>(() => s.Resolver(a.Id, requester.Id, staged.Id, Decision(staged.Version, "reasignar", reviewer2.Id), true, "two", ct));
            // Editing the rule does not change either stage already captured by the request.
            await s.Guardar(a.Id, requester.Id, Rule(reviewer.Id, two.Version, "Una etapa"), "two", ct);
            var first = await s.Resolver(a.Id, reviewer.Id, staged.Id, Decision(staged.Version, "aprobar"), false, "two", ct);
            Assert.Equal("pendiente", first.Estado);
            Assert.Null(first.ResueltaUtc);
            Assert.Null(first.ResueltaPor);
            Assert.Equal<Guid?>(reviewer.Id, first.PrimerAprobadorId);
            Assert.Equal(reviewer2.Id, first.ResponsableId);
            Assert.Null(first.SiguienteResponsableId);
            Assert.Equal(first.Version, (await s.Crear(a.Id, requester.Id, input, "retry-two", ct)).Version);
            await Assert.ThrowsAsync<NotFoundException>(() => s.Resolver(a.Id, reviewer.Id, staged.Id, Decision(first.Version, "aprobar"), false, "two", ct));
            await Assert.ThrowsAsync<BusinessException>(() => s.Resolver(a.Id, requester.Id, staged.Id, Decision(first.Version, "reasignar", reviewer.Id), true, "two", ct));
            var final = await s.Resolver(a.Id, reviewer2.Id, staged.Id, Decision(first.Version, "aprobar"), false, "two", ct);
            Assert.Equal("aprobada", final.Estado);
            Assert.Equal<Guid?>(reviewer2.Id, final.ResueltaPor);
            Assert.Equal<Guid?>(reviewer.Id, final.PrimerAprobadorId);
            Assert.Equal(1, await db.EventosAuditoria.CountAsync(x => x.OrganizacionId == a.Id && x.Accion == "flujo.solicitud.aprobar.etapa"));
            Assert.Contains((await s.Solicitudes(a.Id, ctx, reviewer.Id, false, 1, ct)).Items, x => x.Id == staged.Id);
            var currentRule = (await s.Reglas(a.Id, ctx, 1, true, ct, "Una etapa")).Items.Single();
            Assert.Empty((await s.Reglas(b.Id, ctx, 1, true, ct, "Una etapa")).Items);
            Assert.Single((await s.Solicitudes(a.Id, ctx, requester.Id, false, 1, ct, null, "cancelada")).Items);
            await Assert.ThrowsAsync<BusinessException>(() => s.Solicitudes(a.Id, ctx, requester.Id, false, 1, ct, null, "incorrecto"));
            var linked = create with
            {
                Id = Guid.NewGuid(),
                ReglaVersion = currentRule.Version,
                OrigenSolicitudId = cancelled.Id,
                OrigenVersion = cancelled.Version
            };
            await Assert.ThrowsAsync<NotFoundException>(() => s.Crear(a.Id, reviewer.Id, linked, "linked-other", ct));
            await Assert.ThrowsAsync<ConflictException>(() => s.Crear(a.Id, requester.Id, linked with { OrigenVersion = Guid.NewGuid() }, "linked-stale", ct));
            await Assert.ThrowsAsync<ConflictException>(() => s.Crear(a.Id, requester.Id, linked with
            {
                OrigenSolicitudId = final.Id,
                OrigenVersion = final.Version
            }, "linked-approved", ct));
            var linkedResult = await s.Crear(a.Id, requester.Id, linked, "linked", ct);
            Assert.Equal("pendiente", linkedResult.Estado);
            Assert.Null(linkedResult.PrimerAprobadorId);
            Assert.NotEqual(cancelled.Id, linkedResult.Id);
            Assert.Equal(linkedResult.Id, (await s.Crear(a.Id, requester.Id, linked, "linked-retry", ct)).Id);
            await Assert.ThrowsAsync<ConflictException>(() => s.Crear(a.Id, requester.Id, linked with { Id = Guid.NewGuid() }, "linked-duplicate", ct));
            Assert.Equal("cancelada", (await db.SolicitudesFlujo.AsNoTracking().SingleAsync(x => x.Id == cancelled.Id)).Estado);
            Assert.Single(await db.EventosAuditoria.AsNoTracking().Where(x => x.OrganizacionId == a.Id && x.Accion == "flujo.solicitud.reemitida" && x.Referencia == cancelled.Id.ToString()).ToListAsync());


        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
