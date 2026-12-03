using Orqelith.Tests.Shared;
using OrqelithCobros.Modules.Cobros.Dto;
using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Conciliacion.Services;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Cobros.Repository;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCobros.Modules.Pagos.Repository;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class CrossTenantPaymentsSqlTests
{
    [SqlServerFact, Trait("Category", "SqlServer")]
    public async Task SameActorAndAdministratorOverrideCannotReadOrPayOtherTenant()
    {
        var cs = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("SQL aislado requerido."), "OrqelithCobrosTests_", SqlTestHost.LocalInstance);
        var options = new DbContextOptionsBuilder<CobrosDbContext>().UseSqlServer(cs.ConnectionString).Options;
        var a = new TenantTestScope(Guid.NewGuid());
        var b = new TenantTestScope(Guid.NewGuid(), true);
        var actor = Guid.NewGuid();
        var id = Guid.NewGuid();
        var persona = Guid.NewGuid();
        await using var db = new CobrosDbContext(options, a);
        try
        {
            Assert.False(db.Database.HasPendingModelChanges());
            await db.Database.MigrateAsync();
            Assert.NotEmpty(db.Database.GetMigrations());
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
            db.Cobros.Add(new Cobro
            {
                Id = id,
                UsuarioId = actor,
                PersonaId = persona,
                NombreCliente = "Cliente A",
                Descripcion = "Servicio",
                ValorTotal = 100m,
                SaldoPendiente = 100m,
                Moneda = "COP",
                TipoCobro = TipoCobro.Individual,
                Estado = EstadoCobro.Pendiente,
                FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5))
            });
            await db.SaveChangesAsync();
            await new PagoRepository(db).RegistrarAsync(new Pago
            {
                CobroId = id,
                UsuarioId = actor,
                ClaveIdempotencia = Guid.NewGuid().ToString(),
                RequestHash = new string('A', 64),
                Monto = 10m,
                MetodoPago = "EFECTIVO"
            }, false, actor, true);
            await using var foreign = new CobrosDbContext(options, b);
            var repo = new CobroRepository(foreign);
            var payments = new PagoRepository(foreign);
            Assert.Empty(await repo.GetAsync(new CobrosListRequestDto { Id = id }, actor, true));
            Assert.Empty(await repo.GetAsync(new CobrosListRequestDto { PersonaId = persona }, actor, true));
            Assert.Null(await repo.TryUpdatePendienteAsync(id, actor, new byte[8], "Intento", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), DateTimeOffset.UtcNow, true));
            await Assert.ThrowsAsync<NotFoundException>(() => payments.ObtenerCobroAutorizadoAsync(id, actor, true));
            await Assert.ThrowsAsync<NotFoundException>(() => payments.RegistrarAsync(new Pago
            {
                CobroId = id,
                UsuarioId = actor,
                ClaveIdempotencia = Guid.NewGuid().ToString(),
                RequestHash = new string('B', 64),
                Monto = 5m,
                MetodoPago = "EFECTIVO"
            }, false, actor, true));
            Assert.Empty(await foreign.Pagos.ToListAsync());
            Assert.Empty(await foreign.OutboxEvents.ToListAsync());
            await Assert.ThrowsAsync<NotFoundException>(() => new ConciliacionService(new OrqelithCobros.Modules.Conciliacion.Repository.ConciliacionRepository(foreign)).ConsultarAsync(id));
            await using var noContext = new CobrosDbContext(options, new DenyTenantScope());
            await Assert.ThrowsAsync<UnauthorizedAppException>(() => new ConciliacionService(new OrqelithCobros.Modules.Conciliacion.Repository.ConciliacionRepository(noContext)).ConsultarAsync(id));
            Assert.Empty(await noContext.Cobros.ToListAsync());
            Assert.Empty(await noContext.Pagos.ToListAsync());
            Assert.Empty(await noContext.OutboxEvents.ToListAsync());
            await using var verify = new CobrosDbContext(options, a);
            Assert.Equal(90m, (await verify.Cobros.SingleAsync()).SaldoPendiente);
            Assert.Single(await verify.Pagos.ToListAsync());
            Assert.Equal(a.OrganizationId!.Value, (await verify.OutboxEvents.SingleAsync()).OrganizacionId);
            var report = await new ConciliacionService(new OrqelithCobros.Modules.Conciliacion.Repository.ConciliacionRepository(verify)).ConsultarAsync(id);
            Assert.True(report.LibroConsistente);
            Assert.True(report.EventosValidos);
            Assert.False(report.RequiereRevision);
            Assert.Equal(90m, report.SaldoCalculado);
            Assert.Equal(1, report.EventosPendientes);
            // Simular un registro histórico sin evento, exclusivamente en la base temporal.
            await verify.OutboxEvents.ExecuteDeleteAsync();
            var historical = await new ConciliacionService(new OrqelithCobros.Modules.Conciliacion.Repository.ConciliacionRepository(verify)).ConsultarAsync(id);
            Assert.True(historical.LibroConsistente);
            Assert.Equal(1, historical.EventosSinRegistro);
            Assert.True(historical.RequiereRevision);
            Assert.Empty(await verify.OutboxEvents.ToListAsync());
            Assert.Equal(90m, (await verify.Cobros.AsNoTracking().SingleAsync()).SaldoPendiente);
            Assert.Single(await verify.Pagos.AsNoTracking().ToListAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
