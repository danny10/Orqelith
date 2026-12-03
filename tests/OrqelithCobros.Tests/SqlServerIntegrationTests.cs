using Orqelith.Tests.Shared;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Moq;
using OrqelithCobros.Core;
using OrqelithCobros.Integrations;
using OrqelithCobros.Modules.Cobros.Dto;
using OrqelithCobros.Modules.Cobros.Repository;
using OrqelithCobros.Modules.Cobros.Services;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Pagos.Dto;
using OrqelithCobros.Modules.Pagos.Repository;
using OrqelithCobros.Modules.Pagos.Services;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithCobros.Tests;

/// <summary>
/// Solo se descubren como ejecutables cuando se habilitan explícitamente.
/// Siempre crea una base nueva con prefijo OrqelithCobrosTests_; jamás usa OrqelithCobrosDb.
/// </summary>
public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("ORQELITH_ENABLE_SQL_TESTS") != "1")
            Skip = "Pruebas SQL opcionales: establece ORQELITH_ENABLE_SQL_TESTS=1 y ORQELITH_TEST_SQL_CONNECTION.";
    }
}

public class SqlServerIntegrationTests
{
    private static string NuevaConexionAislada()
    {
        var raw = Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION");
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException("Falta ORQELITH_TEST_SQL_CONNECTION. Use solo localhost.");

        var builder = SqlTestDatabase.Create(raw, "OrqelithCobrosTests_", SqlTestHost.LocalInstance);
        builder.ApplicationName = "Orqelith_xUnit_Tests";
        return builder.ConnectionString;
    }

    private static DbContextOptions<CobrosDbContext> Opciones(string connection) =>
        new DbContextOptionsBuilder<CobrosDbContext>().UseSqlServer(connection).Options;

    private static async Task<(Guid CobroId, Guid UsuarioId)> CrearCobroAsync(
        DbContextOptions<CobrosDbContext> options, decimal monto, string nombreCliente = "Cliente de test")
    {
        var cobro = new Cobro
        {
            Id = Guid.NewGuid(),
            UsuarioId = Guid.NewGuid(),
            PersonaId = Guid.NewGuid(),
            NombreCliente = nombreCliente,
            TipoCobro = TipoCobro.Individual,
            Descripcion = "Operación SQL aislada",
            ValorTotal = monto,
            SaldoPendiente = monto,
            Moneda = "COP",
            Estado = EstadoCobro.Pendiente,
            FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60))
        };
        await using var db = new CobrosDbContext(options, TenantTestScope.Default);
        await db.Cobros.AddAsync(cobro);
        await db.SaveChangesAsync();
        return (cobro.Id, cobro.UsuarioId);
    }

    // Las pruebas de migraciones históricas no pueden materializar entidades del modelo actual:
    // ROW_VERSION todavía no existe en los esquemas anteriores a ConcurrenciaCobros.
    private static async Task<Guid> CrearCobroHistoricoAsync(CobrosDbContext db, decimal monto, string nombreCliente)
    {
        var id = Guid.NewGuid();
        var owner = Guid.NewGuid();
        var persona = Guid.NewGuid();
        var org = TenantTestScope.Default.RequireOrganization();
        var fecha = DateTimeOffset.UtcNow;
        var vencimiento = fecha.UtcDateTime.Date.AddDays(60);
        var descripcion = "Operación SQL aislada";
        var moneda = "COP";
        // Solo fixture de prueba en la base temporal. Valores parametrizados por EF Core.
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO [dbo].[Cobro]
                ([COBRO_ID], [ORGANIZACION_ID], [USUARIO_ID], [PERSONA_ID], [NOMBRE_CLIENTE],
                 [TIPO_COBRO], [DESCRIPCION], [VALOR_TOTAL], [SALDO_PENDIENTE], [MONEDA],
                 [ESTADO], [FECHA_VENCIMIENTO], [FECHA_CREACION_UTC])
            VALUES ({id}, {org}, {owner}, {persona}, {nombreCliente},
                    {(int)TipoCobro.Individual}, {descripcion}, {monto}, {monto}, {moneda},
                    {(int)EstadoCobro.Pendiente}, {vencimiento}, {fecha})
            """);
        Assert.Equal(1, inserted);
        return id;
    }

    private static async Task<T> EnBaseTemporalAsync<T>(
        Func<DbContextOptions<CobrosDbContext>, Task<T>> trabajo)
    {
        var conexion = NuevaConexionAislada();
        var options = Opciones(conexion);
        try
        {
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                Assert.False(db.Database.HasPendingModelChanges());
                await db.Database.MigrateAsync();
                Assert.NotEmpty(db.Database.GetMigrations());
                Assert.Empty(await db.Database.GetPendingMigrationsAsync());
                Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
            }

            return await trabajo(options);
        }
        finally
        {
            // Solo elimina la base cuyo nombre fue generado aquí con prefijo de pruebas.
            await using var db = new CobrosDbContext(options, TenantTestScope.Default);
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task FinancialConstraints_RejectInvalidAmountsAndPreserveCommittedPayment()
    {
        await EnBaseTemporalAsync(async options =>
        {
            var (id, owner) = await CrearCobroAsync(options, 100m);
            await using var db = new CobrosDbContext(options, TenantTestScope.Default);
            var service = new PagoService(new PagoRepository(db));
            await service.RegistrarAsync(id, new RegistrarPagoDto { Monto = 25m, MetodoPago = "EFECTIVO" },
                owner, Guid.NewGuid().ToString(), false, false);
            var payment = await db.Pagos.SingleAsync(p => p.CobroId == id);
            var amountError = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE [dbo].[Cobro] SET [SALDO_PENDIENTE] = -1 WHERE [COBRO_ID] = {id}"));
            Assert.Equal(547, amountError.Number);
            var movementError = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE [dbo].[Pago] SET [MONTO] = 0 WHERE [PAGO_ID] = {payment.Id}"));
            Assert.Equal(547, movementError.Number);
            var kindError = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE [dbo].[Pago] SET [TIPO_MOVIMIENTO] = 2 WHERE [PAGO_ID] = {payment.Id}"));
            Assert.Equal(547, kindError.Number);
            payment.Observacion = "No debe persistirse";
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            db.Entry(payment).State = EntityState.Unchanged;
            db.Pagos.Remove(payment);
            Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
            db.ChangeTracker.Clear();
            Assert.Equal(75m, (await db.Cobros.AsNoTracking().SingleAsync(c => c.Id == id)).SaldoPendiente);
            Assert.Equal(25m, (await db.Pagos.AsNoTracking().SingleAsync(p => p.CobroId == id)).Monto);
            return true;
        });
    }

    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task FinancialConstraints_MigrationRejectsInvalidLegacyDataAndIsReversible()
    {
        const string previous = "20261128010100_ConcurrenciaCobros";
        const string current = "20261130230000_FinancialIntegrityConstraints";
        var options = Opciones(NuevaConexionAislada());
        try
        {
            await using var db = new CobrosDbContext(options, TenantTestScope.Default);
            var migrator = db.Database.GetService<IMigrator>();
            await migrator.MigrateAsync(previous);
            var id = await CrearCobroHistoricoAsync(db, 100m, "Cliente de prueba");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE [dbo].[Cobro] SET [SALDO_PENDIENTE] = -1 WHERE [COBRO_ID] = {id}");
            var error = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync(current));
            Assert.Equal(547, error.Number);
            Assert.DoesNotContain(current, await db.Database.GetAppliedMigrationsAsync());
            // Solo se repara el dato sintético introducido deliberadamente en esta BD temporal.
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE [dbo].[Cobro] SET [SALDO_PENDIENTE] = 100 WHERE [COBRO_ID] = {id}");
            await migrator.MigrateAsync(current);
            Assert.Contains(current, await db.Database.GetAppliedMigrationsAsync());
            Assert.False(db.Database.HasPendingModelChanges());
            await migrator.MigrateAsync(previous);
            Assert.DoesNotContain(current, await db.Database.GetAppliedMigrationsAsync());
            await migrator.MigrateAsync(current);
            Assert.Equal(100m, (await db.Cobros.AsNoTracking().SingleAsync(c => c.Id == id)).SaldoPendiente);
        }
        finally
        {
            await using var db = new CobrosDbContext(options, TenantTestScope.Default);
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task AmpliarNombreClienteCobro_ConservaDatosYBloqueaReversionConNombreLargo()
    {
        const string previous = "20261126140000_OutboxPagos";
        const string current = "20261127140000_AmpliarNombreClienteCobro";
        var options = Opciones(NuevaConexionAislada());
        try
        {
            await using var db = new CobrosDbContext(options, TenantTestScope.Default);
            var migrator = db.Database.GetService<IMigrator>();
            await migrator.MigrateAsync(previous);
            var existingId = await CrearCobroHistoricoAsync(db, 100m, "Cliente de test");
            await migrator.MigrateAsync(current);
            Assert.Contains(current, await db.Database.GetAppliedMigrationsAsync());
            Assert.Equal("Cliente de test", await db.Cobros.Where(c => c.Id == existingId).Select(c => c.NombreCliente).SingleAsync());

            // La reversión sí es posible mientras no haya datos incompatibles.
            await migrator.MigrateAsync(previous);
            Assert.DoesNotContain(current, await db.Database.GetAppliedMigrationsAsync());
            await migrator.MigrateAsync(current);

            var nombre = new string('A', 120) + " " + new string('B', 120);
            var newId = await CrearCobroHistoricoAsync(db, 200m, nombre);
            Assert.Equal(nombre, await db.Cobros.Where(c => c.Id == newId).Select(c => c.NombreCliente).SingleAsync());

            var error = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync(previous));
            Assert.Equal(51004, error.Number);
            Assert.Contains(current, await db.Database.GetAppliedMigrationsAsync());
            Assert.Equal(nombre, await db.Cobros.Where(c => c.Id == newId).Select(c => c.NombreCliente).SingleAsync());
            Assert.Equal("Cliente de test", await db.Cobros.Where(c => c.Id == existingId).Select(c => c.NombreCliente).SingleAsync());

            // Completar la evolución hasta el modelo vigente y verificar ambos registros.
            await migrator.MigrateAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            var existing = await db.Cobros.AsNoTracking().SingleAsync(c => c.Id == existingId);
            var added = await db.Cobros.AsNoTracking().SingleAsync(c => c.Id == newId);
            Assert.Equal("Cliente de test", existing.NombreCliente);
            Assert.Equal(nombre, added.NombreCliente);
            Assert.Equal(100m, existing.SaldoPendiente);
            Assert.Equal(200m, added.SaldoPendiente);
            Assert.Equal(8, existing.RowVersion.Length);
            Assert.Equal(8, added.RowVersion.Length);
        }
        finally
        {
            await using var db = new CobrosDbContext(options, TenantTestScope.Default);
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task AbonoLuegoPagoTotal_DejaSaldoCeroYConservaDosMovimientos()
    {
        await EnBaseTemporalAsync(async options =>
        {
            var (cobroId, usuario) = await CrearCobroAsync(options, 500000m);
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                var sut = new PagoService(new PagoRepository(db));
                var abono = await sut.RegistrarAsync(cobroId,
                    new RegistrarPagoDto
                    {
                        Monto = 200000m,
                        MetodoPago = "TRANSFERENCIA"
                    },
                    usuario, Guid.NewGuid().ToString(), esPagoTotal: false, esAdministrador: false);
                Assert.Equal(300000m, abono.SaldoPosterior);
            }
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                var sut = new PagoService(new PagoRepository(db));
                var pago = await sut.RegistrarAsync(cobroId,
                    new RegistrarPagoDto
                    {
                        Monto = 300000m,
                        MetodoPago = "PSE"
                    },
                    usuario, Guid.NewGuid().ToString(), esPagoTotal: true, esAdministrador: false);
                Assert.Equal(0m, pago.SaldoPosterior);
            }
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                var cobro = await db.Cobros.SingleAsync(c => c.Id == cobroId);
                var movimientos = await db.Pagos.Where(p => p.CobroId == cobroId).ToListAsync();
                Assert.Equal(EstadoCobro.Pagado, cobro.Estado);
                Assert.Equal(0m, cobro.SaldoPendiente);
                Assert.Equal(2, movimientos.Count);
                Assert.Equal(500000m, movimientos.Sum(m => m.Monto));
                var events = await db.OutboxEvents.ToListAsync();
                Assert.Equal(2, events.Count);
                Assert.All(events, e => Assert.Null(e.PublicadoUtc));
                Assert.Equal(movimientos.Select(m => m.Id).OrderBy(x => x), events.Select(e => e.Id).OrderBy(x => x));
            }
            return true;
        });
    }

    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task AbonoMayorAlSaldo_NoDescuentaNiInsertaMovimiento()
    {
        await EnBaseTemporalAsync(async options =>
        {
            var (cobroId, usuario) = await CrearCobroAsync(options, 50000m);
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                var sut = new PagoService(new PagoRepository(db));
                await Assert.ThrowsAsync<ConflictException>(() => sut.RegistrarAsync(
                    cobroId, new RegistrarPagoDto
                    {
                        Monto = 60000m,
                        MetodoPago = "EFECTIVO"
                    },
                    usuario, Guid.NewGuid().ToString(), esPagoTotal: false, esAdministrador: false));
            }
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                Assert.Equal(50000m, (await db.Cobros.SingleAsync(c => c.Id == cobroId)).SaldoPendiente);
                Assert.Equal(0, await db.Pagos.CountAsync());
                Assert.Empty(await db.OutboxEvents.ToListAsync());
            }
            return true;
        });
    }

    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task DosAbonosConcurrentes_ImposibilitanSaldoNegativoODobleDescuento()
    {
        await EnBaseTemporalAsync(async options =>
        {
            var (cobroId, usuario) = await CrearCobroAsync(options, 200000m);

            async Task<bool> IntentarAsync()
            {
                await using var db = new CobrosDbContext(options, TenantTestScope.Default);
                try
                {
                    await new PagoService(new PagoRepository(db)).RegistrarAsync(
                        cobroId, new RegistrarPagoDto
                        {
                            Monto = 150000m,
                            MetodoPago = "PSE"
                        },
                        usuario, Guid.NewGuid().ToString(), esPagoTotal: false, esAdministrador: false);
                    return true;
                }
                catch (ConflictException)
                {
                    return false;
                }
                catch (SqlException ex) when (ex.Number == 1205)
                {
                    return false;
                }
                catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && sql.Number == 1205)
                {
                    return false;
                }
            }

            var intentos = await Task.WhenAll(IntentarAsync(), IntentarAsync());
            Assert.Single(intentos, x => x);
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                var actual = await db.Cobros.SingleAsync(c => c.Id == cobroId);
                Assert.Equal(50000m, actual.SaldoPendiente);
                Assert.Equal(EstadoCobro.Parcial, actual.Estado);
                Assert.Equal(1, await db.Pagos.CountAsync(p => p.CobroId == cobroId));
                Assert.Single(await db.OutboxEvents.ToListAsync());
            }
            return true;
        });
    }

    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task ReintentoDeCobro_ClavesEquivalentes_NoDuplicaCobro()
    {
        await EnBaseTemporalAsync(async options =>
        {
            var actor = Guid.NewGuid();
            var personaId = Guid.NewGuid();
            var key = Guid.NewGuid();
            var clientes = new Mock<IClientesApiClient>();
            clientes.Setup(x => x.GetPersonaAsync(personaId)).ReturnsAsync(new PersonaSummaryDto
            {
                Id = personaId,
                TipoPersona = TipoPersona.Natural,
                NombreDisplay = "Cliente de test",
                Activo = true
            });
            var dto = new CreateCobroDto
            {
                PersonaId = personaId,
                TipoCobro = TipoCobro.Individual,
                Descripcion = "Operación SQL aislada",
                ValorTotal = 100m,
                Moneda = "COP",
                FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60))
            };
            async Task<Guid> Register(string value)
            {
                await using var db = new CobrosDbContext(options, TenantTestScope.Default);
                var service = new CobroService(new CobroRepository(db), new IdempotencyRepository(db),
                    clientes.Object, new AllowModuleAdmissionForTest());
                return (await service.CreateAsync(dto, actor, value)).Id;
            }

            var first = await Register(key.ToString("N"));
            Assert.Equal(first, await Register(key.ToString("B")));
            Assert.Equal(first, await Register(key.ToString("D")));
            await using var db = new CobrosDbContext(options, TenantTestScope.Default);
            Assert.Equal(first, (await db.Cobros.SingleAsync()).Id);
            Assert.Equal(key.ToString("D"), (await db.IdempotencyRecords.SingleAsync()).Clave);
            return true;
        });
    }

    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task ReintentoDePago_NoDuplicaEvento()
    {
        await EnBaseTemporalAsync(async options =>
        {
            var (id, actor) = await CrearCobroAsync(options, 100m);
            var key = Guid.NewGuid();
            var dto = new RegistrarPagoDto
            {
                Monto = 30m,
                MetodoPago = "EFECTIVO"
            };
            Guid paymentId;
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
                paymentId = (await new PagoService(new PagoRepository(db)).RegistrarAsync(id, dto, actor, key.ToString("N"), false, false)).Id;
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
                Assert.Equal(paymentId, (await new PagoService(new PagoRepository(db)).RegistrarAsync(id, dto, actor, key.ToString("B"), false, false)).Id);
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
                Assert.Equal(paymentId, (await new PagoService(new PagoRepository(db)).RegistrarAsync(id, dto, actor, key.ToString("D"), false, false)).Id);
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                Assert.Equal(paymentId, (await db.OutboxEvents.SingleAsync()).Id);
                Assert.Equal(70m, (await db.Cobros.SingleAsync()).SaldoPendiente);
                Assert.Equal(key.ToString("D"), (await db.Pagos.SingleAsync()).ClaveIdempotencia);
            }
            return true;
        });
    }

    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task ErrorAlGuardarOutbox_ReviertePagoSaldoYAuditoria()
    {
        await EnBaseTemporalAsync(async options =>
        {
            var (id, actor) = await CrearCobroAsync(options, 100m);
            int auditBefore;
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                auditBefore = await db.AuditoriaOperaciones.CountAsync();
                // Solo en la base temporal: forzar un fallo en la última escritura de la transacción.
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE [OutboxEvent] ADD CONSTRAINT [CK_TEST_OUTBOX_FAIL] CHECK ([TIPO_EVENTO] <> 'payment.recorded.v1')");
                await Assert.ThrowsAsync<DbUpdateException>(() => new PagoService(new PagoRepository(db))
                    .RegistrarAsync(id, new RegistrarPagoDto
                    {
                        Monto = 30m,
                        MetodoPago = "EFECTIVO"
                    }, actor, Guid.NewGuid().ToString(), false, false));
            }
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                var charge = await db.Cobros.SingleAsync();
                Assert.Equal(100m, charge.SaldoPendiente);
                Assert.Equal(EstadoCobro.Pendiente, charge.Estado);
                Assert.Empty(await db.Pagos.ToListAsync());
                Assert.Empty(await db.OutboxEvents.ToListAsync());
                Assert.Equal(auditBefore, await db.AuditoriaOperaciones.CountAsync());
            }
            return true;
        });
    }

    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task ConsultasCanceladas_NoImpidenConsultarElCobroDespues()
    {
        await EnBaseTemporalAsync(async options =>
        {
            var (id, owner) = await CrearCobroAsync(options, 200m);
            await using var db = new CobrosDbContext(options, TenantTestScope.Default);
            var cobros = new CobroRepository(db);
            var pagos = new PagoRepository(db);
            using var canceled = new CancellationTokenSource();
            canceled.Cancel();
            var token = canceled.Token;
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cobros.GetAsync(new CobrosListRequestDto { Id = id }, owner, false, token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cobros.PageAsync(new CobrosListRequestDto(), owner, false, token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pagos.ObtenerCobroAutorizadoAsync(id, owner, false, token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pagos.ObtenerHistorialAsync(id, new MovimientosListRequestDto(), token));
            Assert.Single(await cobros.GetAsync(new CobrosListRequestDto { Id = id }, owner, false));
            Assert.Equal(200m, (await pagos.ObtenerCobroAutorizadoAsync(id, owner, false)).SaldoPendiente);
            return true;
        });
    }
}
