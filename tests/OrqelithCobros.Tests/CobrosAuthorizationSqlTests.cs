using Orqelith.Tests.Shared;
using OrqelithCobros.Modules.Cobros.Dto;
using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Cobros.Repository;
using OrqelithCobros.Modules.Pagos.Repository;
using OrqelithCobros.Modules.Pagos.Dto;
using OrqelithCobros.Modules.Pagos.Services;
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
        var csb = SqlTestDatabase.Create(raw, "OrqelithCobrosTests_", SqlTestHost.LocalInstance);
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
                Assert.Empty(await repo.GetAsync(new CobrosListRequestDto { Id = cobroId }, otroUsuario, false));
                Assert.Empty(await repo.GetAsync(new CobrosListRequestDto { PersonaId = personaId }, otroUsuario, false));
                var current = (await repo.GetAsync(new CobrosListRequestDto { Id = cobroId }, userId, false)).Single();
                Assert.NotNull(current);
                Assert.Null(await repo.TryUpdatePendienteAsync(cobroId, otroUsuario, current!.RowVersion,
                    "Intento ajeno", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), DateTimeOffset.UtcNow, false));
                Assert.Single(await repo.GetAsync(new CobrosListRequestDto { Id = cobroId }, userId, false));
                // El Administrador del sistema tiene acceso global, pero debe utilizar un JWT con ese rol.
                Assert.Single(await repo.GetAsync(new CobrosListRequestDto { Id = cobroId }, otroUsuario, true));
                Assert.Single(await repo.GetAsync(new CobrosListRequestDto { PersonaId = personaId }, otroUsuario, true));
                Assert.NotNull(await repo.TryUpdatePendienteAsync(cobroId, otroUsuario, current.RowVersion,
                    "Modificado por administrador", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), DateTimeOffset.UtcNow, true));
                var pagos = new PagoRepository(db);
                await Assert.ThrowsAsync<NotFoundException>(() => pagos.ObtenerCobroAutorizadoAsync(cobroId, otroUsuario, false));
                Assert.NotNull(await pagos.ObtenerCobroAutorizadoAsync(cobroId, otroUsuario, true));
                await Assert.ThrowsAsync<NotFoundException>(() => pagos.RegistrarAsync(new Pago
                {
                    CobroId = cobroId,
                    UsuarioId = otroUsuario,
                    ClaveIdempotencia = Guid.NewGuid().ToString(),
                    RequestHash = new string('A', 64),
                    Monto = 10000m,
                    MetodoPago = "EFECTIVO"
                }, false, otroUsuario, false));
                Assert.Equal(0, await db.Pagos.CountAsync());
                // Como administrador sí puede registrar un abono sobre un cobro ajeno.
                var paymentService = new PagoService(pagos);
                var key = Guid.NewGuid().ToString("D");
                var request = new RegistrarPagoDto { Monto = 10000m, MetodoPago = "EFECTIVO" };
                var abonoAdmin = await paymentService.RegistrarAsync(cobroId, request, otroUsuario, key, false, true);
                var replay = await paymentService.RegistrarAsync(cobroId, request, otroUsuario, key, false, true);
                Assert.Equal(abonoAdmin.Id, replay.Id);
                // Same actor, same organization and same key, but no longer an administrator.
                await Assert.ThrowsAsync<NotFoundException>(() => paymentService.RegistrarAsync(cobroId, request, otroUsuario, key, false, false));
                Assert.Single(await db.Pagos.AsNoTracking().ToListAsync());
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
