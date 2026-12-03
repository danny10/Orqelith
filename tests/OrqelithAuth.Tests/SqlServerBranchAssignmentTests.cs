using Orqelith.Tests.Shared;
using OrqelithAuth.Modules.Asignaciones.Repository;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Estructura.Dto;
using OrqelithAuth.Modules.Estructura.Entities;
using OrqelithAuth.Modules.Estructura.Services;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerBranchAssignmentTests
{
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task Assignment_IsVersioned_AndChecksLiveTenantBranchMembershipAndRole()
    {
        var cs = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("Falta conexión de prueba"), "OrqelithAuthTests_", SqlTestHost.LocalInstance);
        var opts = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var db = new AuthDbContext(opts);
        try
        {
            await db.Database.MigrateAsync();
            Assert.False(db.Database.HasPendingModelChanges());
            var a = new Organizacion { Nombre = "Org A" };
            var b = new Organizacion { Nombre = "Org B" };
            var u = new Usuario
            {
                Id = Guid.NewGuid(),
                NombreCompleto = "Operador",
                UserName = "branch-a",
                NormalizedUserName = "BRANCH-A",
                Activo = true,
                EmailConfirmed = true
            };
            var v = new Usuario
            {
                Id = Guid.NewGuid(),
                NombreCompleto = "Otro",
                UserName = "branch-b",
                NormalizedUserName = "BRANCH-B",
                Activo = true,
                EmailConfirmed = true
            };
            db.Organizaciones.AddRange(a, b);
            db.Users.AddRange(u, v);
            var member = new Membresia
            {
                OrganizacionId = a.Id,
                UsuarioId = u.Id,
                Rol = Roles.Operador
            };
            db.Membresias.AddRange(member, new Membresia
            {
                OrganizacionId = b.Id,
                UsuarioId = v.Id,
                Rol = Roles.Consulta
            });
            var branch = new UnidadOrganizacional
            {
                OrganizacionId = a.Id,
                Tipo = "sucursal",
                Codigo = "A",
                Nombre = "Sucursal A"
            };
            var other = new UnidadOrganizacional
            {
                OrganizacionId = b.Id,
                Tipo = "sucursal",
                Codigo = "B",
                Nombre = "Sucursal B"
            };
            var dept = new UnidadOrganizacional
            {
                OrganizacionId = a.Id,
                Tipo = "departamento",
                Codigo = "D",
                Nombre = "Departamento"
            };
            db.UnidadesOrganizacionales.AddRange(branch, other, dept);
            await db.SaveChangesAsync();
            var service = new AsignacionSucursalService(new AsignacionSucursalRepository(db));
            var ctx = Guid.NewGuid();
            CambiarAsignacionSucursalDto Change(bool active, Guid? version = null) => new(a.Id, ctx, version, active, "Prueba asignación");
            Task<bool> Check() => service.TieneAsignacionVigente(a.Id, u.Id, branch.Id, default);
            Assert.False(await Check());
            Assert.Empty((await service.ListarPropias(a.Id, ctx, u.Id, 1, default)).Sucursales);
            await Assert.ThrowsAsync<NotFoundException>(() => service.Cambiar(a.Id, u.Id, other.Id, u.Id, Change(true), "test", default));
            await Assert.ThrowsAsync<NotFoundException>(() => service.Cambiar(a.Id, u.Id, dept.Id, u.Id, Change(true), "test", default));
            await Assert.ThrowsAsync<NotFoundException>(() => service.Cambiar(a.Id, u.Id, branch.Id, v.Id, Change(true), "test", default));
            await service.Cambiar(a.Id, u.Id, branch.Id, u.Id, Change(true), "test", default);
            Assert.True(await Check());
            var own = await service.ListarPropias(a.Id, ctx, u.Id, 1, default);
            Assert.Equal(a.Id, own.OrganizacionId);
            Assert.Equal(ctx, own.ContextoId);
            Assert.Equal(branch.Id, Assert.Single(own.Sucursales).Id);
            Assert.Empty((await service.ListarPropias(b.Id, ctx, u.Id, 1, default)).Sucursales);
            Assert.Empty((await service.ListarPropias(a.Id, ctx, v.Id, 1, default)).Sucursales);
            await Assert.ThrowsAsync<BusinessException>(() => service.ListarPropias(a.Id, ctx, u.Id, 0, default));
            Assert.False(await service.TieneAsignacionVigente(b.Id, u.Id, branch.Id, default));
            Assert.False(await service.TieneAsignacionVigente(a.Id, v.Id, branch.Id, default));
            var page = await service.Listar(a.Id, ctx, branch.Id, 1, default);
            var assigned = Assert.Single(page.Miembros);
            Assert.Equal(u.Id, assigned.UsuarioId);
            Assert.True(assigned.Asignada);
            Assert.NotNull(assigned.Version);
            // Filters must be translated by SQL Server before projecting the member DTO.
            var filtered = await service.Listar(a.Id, ctx, branch.Id, 1, default,
                id: u.Id, busqueda: "Operador");
            Assert.Equal(1, filtered.TotalRegistros);
            Assert.Equal(u.Id, Assert.Single(filtered.Miembros).UsuarioId);
            Assert.Empty((await service.Listar(a.Id, ctx, branch.Id, 1, default,
                id: v.Id, busqueda: "Otro")).Miembros);
            Assert.Empty((await service.Listar(a.Id, ctx, branch.Id, 1, default,
                id: u.Id, busqueda: "Otro")).Miembros);
            Assert.Equal(u.Id, Assert.Single(await service.GetAsync(a.Id, ctx, branch.Id,
                new AssignmentsListDto(Id: u.Id, Busqueda: "Operador"), default)).UsuarioId);
            Assert.Empty(await service.GetAsync(a.Id, ctx, branch.Id,
                new AssignmentsListDto(Id: v.Id), default));
            await Assert.ThrowsAsync<ConflictException>(() => service.Cambiar(a.Id, u.Id, branch.Id, u.Id, Change(false), "test", default));
            member.Activa = false;
            await db.SaveChangesAsync();
            Assert.False(await Check());
            member.Activa = true;
            member.Rol = Roles.AdministradorEmpresa;
            await db.SaveChangesAsync();
            Assert.False(await Check());
            member.Rol = Roles.Operador;
            u.Activo = false;
            await db.SaveChangesAsync();
            Assert.False(await Check());
            u.Activo = true;
            branch.Activa = false;
            await db.SaveChangesAsync();
            Assert.False(await Check());
            // Revocation is still possible on an inactive branch.
            await service.Cambiar(a.Id, u.Id, branch.Id, u.Id, Change(false, assigned.Version), "test", default);
            branch.Activa = true;
            await db.SaveChangesAsync();
            Assert.False(await Check());
            Assert.Empty((await service.ListarPropias(a.Id, ctx, u.Id, 1, default)).Sucursales);
            Assert.Equal(2, await db.EventosAuditoria.CountAsync(e => e.Accion == "estructura.sucursal.asignacion.actualizada"));
            Assert.False((await service.Listar(a.Id, ctx, branch.Id, 1, default)).Miembros.Single().Asignada);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
