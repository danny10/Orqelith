using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Core;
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

        var builder = new SqlConnectionStringBuilder(raw);
        var server = builder.DataSource.Trim();
        var local = server.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                    server.Equals(".", StringComparison.OrdinalIgnoreCase) ||
                    server.Equals("(local)", StringComparison.OrdinalIgnoreCase) ||
                    server.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                    server.StartsWith(".\\", StringComparison.OrdinalIgnoreCase) ||
                    server.StartsWith("localhost\\", StringComparison.OrdinalIgnoreCase);
        if (!local)
            throw new InvalidOperationException("Por seguridad las pruebas SQL solo permiten una instancia local.");

        // Se fuerza un nombre nuevo incluso si la conexión proporcionada indica otra base.
        builder.InitialCatalog = "OrqelithCobrosTests_" + Guid.NewGuid().ToString("N");
        builder.ApplicationName = "Orqelith_xUnit_Tests";
        return builder.ConnectionString;
    }

    private static DbContextOptions<CobrosDbContext> Opciones(string connection) =>
        new DbContextOptionsBuilder<CobrosDbContext>().UseSqlServer(connection).Options;

    private static async Task<(Guid CobroId, Guid UsuarioId)> CrearCobroAsync(
        DbContextOptions<CobrosDbContext> options, decimal monto)
    {
        var cobro = new Cobro
        {
            Id = Guid.NewGuid(), UsuarioId = Guid.NewGuid(), PersonaId = Guid.NewGuid(),
            NombreCliente = "Cliente de test", TipoCobro = TipoCobro.Individual,
            Descripcion = "Operación SQL aislada", ValorTotal = monto, SaldoPendiente = monto,
            Moneda = "COP", Estado = EstadoCobro.Pendiente,
            FechaVencimiento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60))
        };
        await using var db = new CobrosDbContext(options, TenantTestScope.Default);
        await db.Cobros.AddAsync(cobro);
        await db.SaveChangesAsync();
        return (cobro.Id, cobro.UsuarioId);
    }

    private static async Task<T> EnBaseTemporalAsync<T>(
        Func<DbContextOptions<CobrosDbContext>, Task<T>> trabajo)
    {
        var conexion = NuevaConexionAislada();
        var options = Opciones(conexion);
        await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            await db.Database.EnsureCreatedAsync();

        try { return await trabajo(options); }
        finally
        {
            // Solo elimina la base cuyo nombre fue generado aquí con prefijo de pruebas.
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
                var abono = await sut.RegistrarAbonoAsync(cobroId,
                    new RegistrarPagoDto { Monto = 200000m, MetodoPago = "TRANSFERENCIA" },
                    usuario, Guid.NewGuid().ToString(), false);
                Assert.Equal(300000m, abono.SaldoPosterior);
            }
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                var sut = new PagoService(new PagoRepository(db));
                var pago = await sut.RegistrarPagoTotalAsync(cobroId,
                    new RegistrarPagoDto { Monto = 300000m, MetodoPago = "PSE" },
                    usuario, Guid.NewGuid().ToString(), false);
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
                await Assert.ThrowsAsync<ConflictException>(() => sut.RegistrarAbonoAsync(
                    cobroId, new RegistrarPagoDto { Monto = 60000m, MetodoPago = "EFECTIVO" },
                    usuario, Guid.NewGuid().ToString(), false));
            }
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                Assert.Equal(50000m, (await db.Cobros.SingleAsync(c => c.Id == cobroId)).SaldoPendiente);
                Assert.Equal(0, await db.Pagos.CountAsync());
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
                    await new PagoService(new PagoRepository(db)).RegistrarAbonoAsync(
                        cobroId, new RegistrarPagoDto { Monto = 150000m, MetodoPago = "PSE" },
                        usuario, Guid.NewGuid().ToString(), false);
                    return true;
                }
                catch (ConflictException) { return false; }
                catch (SqlException ex) when (ex.Number == 1205) { return false; }
                catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && sql.Number == 1205)
                { return false; }
            }

            var intentos = await Task.WhenAll(IntentarAsync(), IntentarAsync());
            Assert.Single(intentos, x => x);
            await using (var db = new CobrosDbContext(options, TenantTestScope.Default))
            {
                var actual = await db.Cobros.SingleAsync(c => c.Id == cobroId);
                Assert.Equal(50000m, actual.SaldoPendiente);
                Assert.Equal(EstadoCobro.Parcial, actual.Estado);
                Assert.Equal(1, await db.Pagos.CountAsync(p => p.CobroId == cobroId));
            }
            return true;
        });
    }
}
