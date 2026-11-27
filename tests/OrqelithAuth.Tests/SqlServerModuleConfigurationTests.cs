using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Modulos.Services;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerModuleConfigurationTests
{
    [AuthSqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task Configuracion_Aislamiento_Concurrencia_AuditoriaYReanudacion()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("Falta conexión de prueba"));
        var host = cs.DataSource.Trim().ToLowerInvariant();
        if (!(host is "localhost" or "." or "(local)" or "127.0.0.1" || host.StartsWith("localhost\\") || host.StartsWith(".\\")))
            throw new InvalidOperationException("Solo SQL Server local");
        cs.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
        var opts = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var db = new AuthDbContext(opts);
        try
        {
            await db.Database.MigrateAsync();
            Assert.False(db.Database.HasPendingModelChanges());
            var a = new Organizacion { Nombre = "Empresa A" };
            var b = new Organizacion { Nombre = "Empresa B" };
            db.Organizaciones.AddRange(a, b);
            await db.SaveChangesAsync();
            var configuration = new ModuleConfiguration(db);
            var actor = Guid.NewGuid();
            var ctx = Guid.NewGuid();
            var code = BusinessModules.Cobros;
            Assert.Empty(await configuration.ReadAsync(a.Id, default));
            await configuration.SetAsync(a.Id, actor, code, new(a.Id, ctx, false, null, "Pausa operativa"), "trace-a", default);
            var paused = (await configuration.ReadAsync(a.Id, default))[code];
            Assert.False(paused.AdmiteAltas);
            Assert.NotNull(paused.Version);
            Assert.Empty(await configuration.ReadAsync(b.Id, default));
            await Assert.ThrowsAsync<ConflictException>(() => configuration.SetAsync(a.Id, actor, code,
                new(a.Id, ctx, true, null, "Versión anterior"), "trace-b", default));
            await Assert.ThrowsAsync<ForbiddenAppException>(() => configuration.SetAsync(a.Id, actor, code,
                new(b.Id, ctx, true, paused.Version, "Contexto ajeno"), "trace-c", default));
            await Assert.ThrowsAsync<BusinessException>(() => configuration.SetAsync(a.Id, actor, BusinessModules.Pagos,
                new(a.Id, ctx, false, null, "No permitido"), "trace-d", default));
            await configuration.SetAsync(a.Id, actor, code, new(a.Id, ctx, true, paused.Version, "Reanudar operación"), "trace-e", default);
            var resumed = (await configuration.ReadAsync(a.Id, default))[code];
            Assert.True(resumed.AdmiteAltas);
            Assert.NotEqual(paused.Version, resumed.Version);
            Assert.Equal(2, await db.EventosAuditoria.CountAsync(x => x.OrganizacionId == a.Id && x.Accion == "modulo.admision.actualizada"));
            Assert.Empty(await configuration.ReadAsync(b.Id, default));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
