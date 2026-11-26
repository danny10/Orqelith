using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Core;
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
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("SQL aislado requerido."));
        var host = cs.DataSource.Trim().ToLowerInvariant();
        if (!(host is "localhost" or "." or "(local)" or "127.0.0.1" || host.StartsWith("localhost\\") || host.StartsWith(".\\"))) throw new InvalidOperationException("Solo SQL local.");
        cs.InitialCatalog = "OrqelithCobrosTests_" + Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<CobrosDbContext>().UseSqlServer(cs.ConnectionString).Options;
        var a = new TenantTestScope(Guid.NewGuid()); var b = new TenantTestScope(Guid.NewGuid(), true);
        var actor = Guid.NewGuid(); var id = Guid.NewGuid(); var persona = Guid.NewGuid();
        await using var db = new CobrosDbContext(options, a);
        try
        {
            await db.Database.EnsureCreatedAsync();
            db.Cobros.Add(new Cobro { Id=id, UsuarioId=actor, PersonaId=persona, NombreCliente="Cliente A", Descripcion="Servicio", ValorTotal=100m, SaldoPendiente=100m, Moneda="COP", TipoCobro=TipoCobro.Individual, Estado=EstadoCobro.Pendiente, FechaVencimiento=DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)) });
            await db.SaveChangesAsync();
            await new PagoRepository(db).RegistrarAsync(new Pago { CobroId=id, UsuarioId=actor, ClaveIdempotencia=Guid.NewGuid().ToString(), RequestHash=new string('A',64), Monto=10m, MetodoPago="EFECTIVO" }, false, actor, true);
            await using var foreign = new CobrosDbContext(options,b);
            var repo = new CobroRepository(foreign); var payments = new PagoRepository(foreign);
            Assert.Null(await repo.GetByIdAsync(id, actor, true));
            Assert.Empty(await repo.GetByPersonaAsync(persona, actor, true));
            Assert.False(await repo.TryUpdatePendienteAsync(id, actor,"Intento",DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)),DateTimeOffset.UtcNow,true));
            await Assert.ThrowsAsync<NotFoundException>(()=>payments.ObtenerCobroAutorizadoAsync(id,actor,true));
            await Assert.ThrowsAsync<NotFoundException>(()=>payments.RegistrarAsync(new Pago { CobroId=id,UsuarioId=actor,ClaveIdempotencia=Guid.NewGuid().ToString(),RequestHash=new string('B',64),Monto=5m,MetodoPago="EFECTIVO" },false,actor,true));
            Assert.Empty(await foreign.Pagos.ToListAsync());
            await using var noContext = new CobrosDbContext(options,new DenyTenantScope());
            Assert.Empty(await noContext.Cobros.ToListAsync()); Assert.Empty(await noContext.Pagos.ToListAsync());
            await using var verify = new CobrosDbContext(options,a);
            Assert.Equal(90m,(await verify.Cobros.SingleAsync()).SaldoPendiente); Assert.Single(await verify.Pagos.ToListAsync());
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }
}
