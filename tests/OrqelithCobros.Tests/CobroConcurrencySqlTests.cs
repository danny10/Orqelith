using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Cobros.Repository;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCobros.Modules.Pagos.Repository;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class CobroConcurrencySqlTests
{
    private static DbContextOptions<CobrosDbContext> Options()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("Falta ORQELITH_TEST_SQL_CONNECTION."));
        var host = cs.DataSource.Trim().ToLowerInvariant();
        if (!(host is "localhost" or "." or "(local)" or "127.0.0.1" || host.StartsWith("localhost\\") || host.StartsWith(".\\")))
            throw new InvalidOperationException("Solo SQL local aislado para pruebas.");
        cs.InitialCatalog = "OrqelithCobrosTests_" + Guid.NewGuid().ToString("N");
        cs.ApplicationName = "Orqelith_Cobros_Concurrencia_xUnit";
        return new DbContextOptionsBuilder<CobrosDbContext>().UseSqlServer(cs.ConnectionString).Options;
    }

    private static Cobro NewCharge(Guid owner) => new()
    {
        UsuarioId = owner,
        PersonaId = Guid.NewGuid(),
        NombreCliente = "Cliente ficticio",
        Descripcion = "Original",
        TipoCobro = TipoCobro.Individual,
        ValorTotal = 100m,
        SaldoPendiente = 100m,
        FechaVencimiento = new DateOnly(2027, 1, 31)
    };

    private static async Task MigrateAsync(CobrosDbContext db)
    {
        Assert.False(db.Database.HasPendingModelChanges());
        await db.Database.MigrateAsync();
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
    }

    [SqlServerFact, Trait("Category", "SqlServer")]
    public async Task ConcurrentEditsAllowExactlyOneCommitAndOneAudit()
    {
        var options = Options();
        var owner = Guid.NewGuid();
        var charge = NewCharge(owner);
        await using var setup = new CobrosDbContext(options, TenantTestScope.Default);
        try
        {
            await MigrateAsync(setup);
            setup.Cobros.Add(charge);
            await setup.SaveChangesAsync();
            Assert.Equal(8, charge.RowVersion.Length);
            await using var first = new CobrosDbContext(options, TenantTestScope.Default);
            await using var second = new CobrosDbContext(options, TenantTestScope.Default);
            var a = new CobroRepository(first);
            var b = new CobroRepository(second);
            var oldA = (await a.GetByIdAsync(charge.Id, owner))!.RowVersion;
            var oldB = (await b.GetByIdAsync(charge.Id, owner))!.RowVersion;
            Assert.Equal(oldA, oldB);
            await using (var foreign = new CobrosDbContext(options, new TenantTestScope(Guid.NewGuid(), true)))
            {
                Assert.Null(await new CobroRepository(foreign).TryUpdatePendienteAsync(charge.Id, owner, oldA,
                    "Intruso", charge.FechaVencimiento, DateTimeOffset.UtcNow, true));
            }
            var results = await Task.WhenAll(
                a.TryUpdatePendienteAsync(charge.Id, owner, oldA, "Usuario A", charge.FechaVencimiento, DateTimeOffset.UtcNow),
                b.TryUpdatePendienteAsync(charge.Id, owner, oldB, "Usuario B", charge.FechaVencimiento, DateTimeOffset.UtcNow));
            var winner = Assert.Single(results.OfType<Cobro>());
            Assert.False(oldA.SequenceEqual(winner.RowVersion));
            await using var verify = new CobrosDbContext(options, TenantTestScope.Default);
            var current = await verify.Cobros.AsNoTracking().SingleAsync(c => c.Id == charge.Id);
            Assert.Equal(winner.Descripcion, current.Descripcion);
            Assert.Equal(winner.RowVersion, current.RowVersion);
            Assert.Equal(100m, current.SaldoPendiente);
            Assert.Equal(1, await verify.AuditoriaOperaciones.CountAsync(x => x.RegistroId == charge.Id && x.Operacion == "ACTUALIZAR"));
        }
        finally
        {
            await setup.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact, Trait("Category", "SqlServer")]
    public async Task OldEditCannotOverwritePaymentAndMigrationPreservesLedger()
    {
        var options = Options();
        var owner = Guid.NewGuid();
        var charge = NewCharge(owner);
        await using var setup = new CobrosDbContext(options, TenantTestScope.Default);
        try
        {
            await MigrateAsync(setup);
            setup.Cobros.Add(charge);
            await setup.SaveChangesAsync();
            await using var editor = new CobrosDbContext(options, TenantTestScope.Default);
            var repo = new CobroRepository(editor);
            var old = (await repo.GetByIdAsync(charge.Id, owner))!.RowVersion;
            await using (var payments = new CobrosDbContext(options, TenantTestScope.Default))
            {
                await new PagoRepository(payments).RegistrarAsync(new Pago
                {
                    CobroId = charge.Id,
                    UsuarioId = owner,
                    ClaveIdempotencia = Guid.NewGuid().ToString(),
                    RequestHash = new string('A', 64),
                    Monto = 10m,
                    MetodoPago = "EFECTIVO"
                }, false, owner);
            }
            Assert.Null(await repo.TryUpdatePendienteAsync(charge.Id, owner, old, "No guardar", charge.FechaVencimiento, DateTimeOffset.UtcNow));
            await using (var verify = new CobrosDbContext(options, TenantTestScope.Default))
            {
                var paid = await verify.Cobros.AsNoTracking().SingleAsync(c => c.Id == charge.Id);
                Assert.False(old.SequenceEqual(paid.RowVersion));
                Assert.Equal(90m, paid.SaldoPendiente);
                Assert.Equal(EstadoCobro.Parcial, paid.Estado);
                Assert.Equal("Original", paid.Descripcion);
                Assert.Equal(0, await verify.AuditoriaOperaciones.CountAsync(x => x.RegistroId == charge.Id && x.Operacion == "ACTUALIZAR"));
            }
            // Downgrade and upgrade only this additive migration in the isolated database.
            var migrator = setup.GetService<IMigrator>();
            await migrator.MigrateAsync("20261127140000_AmpliarNombreClienteCobro");
            await migrator.MigrateAsync();
            await using var restored = new CobrosDbContext(options, TenantTestScope.Default);
            var after = await restored.Cobros.AsNoTracking().SingleAsync(c => c.Id == charge.Id);
            Assert.Equal(8, after.RowVersion.Length);
            Assert.Equal(90m, after.SaldoPendiente);
            Assert.Equal(EstadoCobro.Parcial, after.Estado);
            Assert.Single(await restored.Pagos.ToListAsync());
            Assert.Single(await restored.OutboxEvents.ToListAsync());
        }
        finally
        {
            await setup.Database.EnsureDeletedAsync();
        }
    }
}
