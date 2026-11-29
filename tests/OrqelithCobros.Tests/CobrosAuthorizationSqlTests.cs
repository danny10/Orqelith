using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Cobros.Repository;
using OrqelithCobros.Modules.Pagos.Repository;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithCobros.Tests;

public class CobrosAuthorizationSqlTests
{
    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task CobroDeOtroUsuario_OperadorDenegado_AdministradorAutorizado()
    {
        var raw = Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("Falta ORQELITH_TEST_SQL_CONNECTION.");
        var csb = new SqlConnectionStringBuilder(raw);
        var host = csb.DataSource.Trim();
        var local = host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                    host.Equals(".", StringComparison.OrdinalIgnoreCase) ||
                    host.Equals("(local)", StringComparison.OrdinalIgnoreCase) ||
                    host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                    host.StartsWith(".\\", StringComparison.OrdinalIgnoreCase) ||
                    host.StartsWith("localhost\\", StringComparison.OrdinalIgnoreCase);
        if (!local)
            throw new InvalidOperationException("Solo SQL local para las pruebas.");
        csb.InitialCatalog = "OrqelithCobrosTests_" + Guid.NewGuid().ToString("N");
        csb.ApplicationName = "Orqelith_Cobros_xUnit";
        var options = new DbContextOptionsBuilder<CobrosDbContext>().UseSqlServer(csb.ConnectionString).Options;
        var userId = Guid.NewGuid();
        var otroUsuario = Guid.NewGuid();
        var personaId = Guid.NewGuid();
        var cobroId = Guid.NewGuid();
        try
        {
            await using (var setup = new CobrosDbContext(options, TenantTestScope.Default))
            {
                Assert.False(setup.Database.HasPendingModelChanges());
                await setup.Database.MigrateAsync();
                Assert.NotEmpty(setup.Database.GetMigrations());
                Assert.Empty(await setup.Database.GetPendingMigrationsAsync());
                Assert.Equal(setup.Database.GetMigrations(), await setup.Database.GetAppliedMigrationsAsync());
            }

            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                db.Cobros.Add(new Cobro
                {
                    Id = cobroId,
                    UsuarioId = userId,
                    PersonaId = personaId,
                    NombreCliente = "Cliente",
                    Descripcion = "Servicio",
                    ValorTotal = 100000m,
                    SaldoPendiente = 100000m,
                    Moneda = "COP",
                    TipoCobro = TipoCobro.Individual,
                    Estado = EstadoCobro.Pendiente,
                    FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5))
                });
                await db.SaveChangesAsync();
            }
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                var repo = new CobroRepository(db);
                Assert.Null(await repo.GetByIdAsync(cobroId, otroUsuario));
                Assert.Empty(await repo.GetByPersonaAsync(personaId, otroUsuario));
                var current = await repo.GetByIdAsync(cobroId, userId);
                Assert.NotNull(current);
                Assert.Null(await repo.TryUpdatePendienteAsync(cobroId, otroUsuario, current!.RowVersion,
                    "Intento ajeno", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), DateTimeOffset.UtcNow));
                Assert.NotNull(await repo.GetByIdAsync(cobroId, userId));
                // El Administrador del sistema tiene acceso global, pero debe utilizar un JWT con ese rol.
                Assert.NotNull(await repo.GetByIdAsync(cobroId, otroUsuario, true));
                Assert.Single(await repo.GetByPersonaAsync(personaId, otroUsuario, true));
                Assert.NotNull(await repo.TryUpdatePendienteAsync(cobroId, otroUsuario, current.RowVersion,
                    "Modificado por administrador", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), DateTimeOffset.UtcNow, true));
                var pagos = new PagoRepository(db);
                await Assert.ThrowsAsync<NotFoundException>(() => pagos.ObtenerCobroAutorizadoAsync(cobroId, otroUsuario));
                Assert.NotNull(await pagos.ObtenerCobroAutorizadoAsync(cobroId, otroUsuario, true));
                await Assert.ThrowsAsync<NotFoundException>(() => pagos.RegistrarAsync(new Pago
                {
                    CobroId = cobroId,
                    UsuarioId = otroUsuario,
                    ClaveIdempotencia = Guid.NewGuid().ToString(),
                    RequestHash = new string('A', 64),
                    Monto = 10000m,
                    MetodoPago = "EFECTIVO"
                }, false, otroUsuario));
                Assert.Equal(0, await db.Pagos.CountAsync());
                // Como administrador sí puede registrar un abono sobre un cobro ajeno.
                var abonoAdmin = new Pago
                {
                    CobroId = cobroId,
                    UsuarioId = otroUsuario,
                    ClaveIdempotencia = Guid.NewGuid().ToString(),
                    RequestHash = new string('B', 64),
                    Monto = 10000m,
                    MetodoPago = "EFECTIVO"
                };
                await pagos.RegistrarAsync(abonoAdmin, false, otroUsuario, true);
                Assert.Equal(90000m, (await db.Cobros.AsNoTracking().SingleAsync(c => c.Id == cobroId)).SaldoPendiente);
            }
        }
        finally
        {
            await using var db = new CobrosDbContext(options, TenantTestScope.Default);
            await db.Database.EnsureDeletedAsync();
        }
    }
}
