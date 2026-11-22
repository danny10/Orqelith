using System;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithClientes.Core;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithCommon.Contracts.Clientes;
using Xunit;
namespace OrqelithClientes.Tests;
public sealed class TenantBoundarySqlTests
{
    [ClientesSqlFact]
    [Trait("Category", "SqlServer")]
    public async System.Threading.Tasks.Task MismoIdNoSeVeEntreOrganizaciones_InclusoConFiltroAdmin()
    {
        var raw = Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("Configure SQL aislado de pruebas.");
        var builder = new SqlConnectionStringBuilder(raw);
        if (!builder.DataSource.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
            !builder.DataSource.Equals(".", StringComparison.OrdinalIgnoreCase) &&
            !builder.DataSource.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Únicamente SQL local aislado.");
        builder.InitialCatalog = "OrqelithTenantTests_" + Guid.NewGuid().ToString("N");
        var opts = new DbContextOptionsBuilder<ClientesDbContext>().UseSqlServer(builder.ConnectionString).Options;
        var orgA = new TenantTestScope(Guid.NewGuid());
        var orgB = new TenantTestScope(Guid.NewGuid());
        var person = new Persona { TipoDocumento = "CC", NumeroDocumento = "1001", TipoPersona = TipoPersona.Natural,
            Nombres = "Prueba", Apellidos = "A", Email = "a@test.local", PropietarioUsuarioId = Guid.NewGuid() };
        await using var setup = new ClientesDbContext(opts, orgA);
        await setup.Database.EnsureCreatedAsync();
        try
        {
            setup.Personas.Add(person);
            await setup.SaveChangesAsync();
            await using var another = new ClientesDbContext(opts, orgB);
            Assert.Null(await another.Personas.SingleOrDefaultAsync(x => x.Id == person.Id));
            Assert.Empty(await another.Personas.ToListAsync());
            await using var same = new ClientesDbContext(opts, orgA);
            Assert.NotNull(await same.Personas.SingleOrDefaultAsync(x => x.Id == person.Id));
        }
        finally { await setup.Database.EnsureDeletedAsync(); }
    }
}
