using Orqelith.Tests.Shared;
using OrqelithAuth.Modules.Estructura.Dto;
using OrqelithAuth.Modules.Estructura.Repository;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Estructura.Services;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerStructureTests
{
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task Structure_Isolated_Concurrent_Audited_AndUnique()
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
            db.Organizaciones.AddRange(a, b);
            await db.SaveChangesAsync();
            var service = new EstructuraService(new EstructuraRepository(db));
            var actor = Guid.NewGuid();
            var ctx = Guid.NewGuid();
            var unit = await service.Crear(a.Id, actor, new(a.Id, ctx, "sucursal", "principal", "Principal", "Alta inicial"), "t1", default);
            Assert.Equal("PRINCIPAL", unit.Codigo);
            Assert.Single((await service.Listar(a.Id, ctx, "sucursal", 1, default)).Unidades);
            Assert.Empty((await service.Listar(b.Id, ctx, "sucursal", 1, default)).Unidades);
            Assert.Empty((await service.Listar(a.Id, ctx, "departamento", 1, default)).Unidades);
            await Assert.ThrowsAsync<NotFoundException>(() => service.Actualizar(b.Id, actor, unit.Id, new ActualizarUnidadDto { OrganizacionId = b.Id, ContextoId = ctx, Version = unit.Version, Nombre = "Ajena", Activa = false, Motivo = "Intento ajeno" }, "t2", default));
            var updated = await service.Actualizar(a.Id, actor, unit.Id, new ActualizarUnidadDto { OrganizacionId = a.Id, ContextoId = ctx, Version = unit.Version, Nombre = "Principal", Activa = false, Motivo = "Cierre de unidad" }, "t3", default);
            Assert.False(updated.Activa);
            Assert.NotEqual(unit.Version, updated.Version);
            await Assert.ThrowsAsync<ConflictException>(() => service.Actualizar(a.Id, actor, unit.Id, new ActualizarUnidadDto { OrganizacionId = a.Id, ContextoId = ctx, Version = unit.Version, Nombre = "Anterior", Activa = true, Motivo = "Versión anterior" }, "t4", default));
            await using (var other = new AuthDbContext(opts))
            {
                var duplicate = new EstructuraService(new EstructuraRepository(other));
                await Assert.ThrowsAsync<ConflictException>(() => duplicate.Crear(a.Id, actor, new(a.Id, ctx, "sucursal", "PRINCIPAL", "Duplicada", "Alta duplicada"), "t5", default));
            }
            Assert.Equal(2, await db.EventosAuditoria.CountAsync(x => x.OrganizacionId == a.Id && x.Accion.StartsWith("estructura.unidad.")));
            var otherUnit = await service.Crear(b.Id, actor, new(b.Id, ctx, "sucursal", "PRINCIPAL", "Otra", "Alta inicial"), "t6", default);
            Assert.NotEqual(unit.Id, otherUnit.Id);
            // The shared paginator reads the actual tenant-filtered total and respects the requested size.
            for (var i = 0; i < 10; i++)
                await service.Crear(a.Id, actor, new(a.Id, ctx, "sucursal", $"P{i:D2}", $"Sucursal {i}", "Alta paginación"), "page", default);
            var firstPage = await service.Listar(a.Id, ctx, "sucursal", 1, default, 10);
            var secondPage = await service.Listar(a.Id, ctx, "sucursal", 2, default, 10);
            Assert.Equal(11, firstPage.TotalRegistros);
            Assert.Equal(2, firstPage.TotalPaginas);
            Assert.Equal(10, firstPage.Unidades.Count);
            Assert.True(firstPage.HayMas);
            Assert.Single(secondPage.Unidades);
            Assert.False(secondPage.HayMas);
            Assert.DoesNotContain(secondPage.Unidades[0].Id, firstPage.Unidades.Select(u => u.Id));
            Assert.Equal(1, (await service.Listar(b.Id, ctx, "sucursal", 1, default, 10)).TotalRegistros);
            await Assert.ThrowsAsync<BusinessException>(() => service.Listar(a.Id, ctx, "sucursal", 1, default, 11));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
