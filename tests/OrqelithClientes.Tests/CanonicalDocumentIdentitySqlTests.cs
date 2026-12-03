using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Orqelith.Tests.Shared;
using OrqelithClientes.Core;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Empresas.Repository;
using OrqelithClientes.Modules.Empresas.Services;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Repository;
using OrqelithClientes.Modules.Personas.Services;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class CanonicalDocumentIdentitySqlTests
{
    private static DbContextOptions<ClientesDbContext> Options()
    {
        var cs = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("Falta ORQELITH_TEST_SQL_CONNECTION."), "OrqelithClientesTests_", SqlTestHost.LocalInstance);
        return new DbContextOptionsBuilder<ClientesDbContext>().UseSqlServer(cs.ConnectionString).Options;
    }

    private static CreatePersonaDto Person(string doc) => new()
    {
        TipoPersona = TipoPersona.Natural,
        TipoDocumento = "CC",
        NumeroDocumento = doc,
        Nombres = "Synthetic",
        Apellidos = "Test",
        Email = "document@example.test"
    };

    private static PersonaService Service(ClientesDbContext db) => new(new PersonaRepository(db), new AllowModuleAdmissionForTest());

    [ClientesSqlFact, Trait("Category", "SqlServer")]
    public async Task FormattedDocumentsConflictAcrossOwnersButNotAcrossOrganizationsAndPreserveDisplay()
    {
        var options = Options();
        var actor = Guid.NewGuid();
        await using var db = new ClientesDbContext(options, TenantTestScope.Default);
        try
        {
            Assert.False(db.Database.HasPendingModelChanges());
            await db.Database.MigrateAsync();
            var original = await Service(db).CreateAsync(Person("001.23-4"), actor);
            Assert.Equal("001.23-4", original.NumeroDocumento);
            await using (var duplicate = new ClientesDbContext(options, TenantTestScope.Default))
                await Assert.ThrowsAsync<ConflictException>(() => Service(duplicate).CreateAsync(Person("001234"), Guid.NewGuid()));
            await Assert.ThrowsAsync<ConflictException>(() => Service(db).CreateAsync(Person("001234"), actor));
            var companies = new EmpresaService(new EmpresaRepository(db), new AllowModuleAdmissionForTest());
            await Assert.ThrowsAsync<ConflictException>(() => companies.CreateAsync(new CrearEmpresaDto
            {
                TipoDocumento = "CC",
                NumeroDocumento = "001234",
                RazonSocial = "Synthetic Company",
                Email = "company@example.test"
            }, actor));
            await using var other = new ClientesDbContext(options, new TenantTestScope(Guid.NewGuid()));
            Assert.Equal("001234", (await Service(other).CreateAsync(Person("001234"), actor)).NumeroDocumento);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [ClientesSqlFact, Trait("Category", "SqlServer")]
    public async Task MigrationPreservesOriginalAndCanRollbackWithoutChangingDocument()
    {
        var options = Options();
        await using var db = new ClientesDbContext(options, TenantTestScope.Default);
        try
        {
            await db.Database.MigrateAsync();
            var created = await Service(db).CreateAsync(Person("001.23-4"), Guid.NewGuid());
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261128010000_ConcurrenciaClientes");
            await migrator.MigrateAsync();
            await using var verify = new ClientesDbContext(options, TenantTestScope.Default);
            var row = await verify.Personas.SingleAsync(x => x.Id == created.Id);
            Assert.Equal("001.23-4", row.NumeroDocumento);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [ClientesSqlFact, Trait("Category", "SqlServer")]
    public async Task LegacyCollisionAbortsMigrationAndPreservesBothRows()
    {
        var options = Options();
        await using var db = new ClientesDbContext(options, TenantTestScope.Default);
        try
        {
            await db.Database.MigrateAsync();
            var created = await Service(db).CreateAsync(Person("001.23-4"), Guid.NewGuid());
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261128010000_ConcurrenciaClientes");
            await db.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO [Persona]
                ([PERSONA_ID],[ORGANIZACION_ID],[PROPIETARIO_USUARIO_ID],[TIPO_PERSONA],[TIPO_DOCUMENTO],[NUMERO_DOCUMENTO],[NOMBRES],[APELLIDOS],[EMAIL],[PAIS],[ACTIVO],[FECHA_CREACION_UTC])
                SELECT {Guid.NewGuid()},[ORGANIZACION_ID],[PROPIETARIO_USUARIO_ID],[TIPO_PERSONA],[TIPO_DOCUMENTO],N'001234',[NOMBRES],[APELLIDOS],[EMAIL],[PAIS],[ACTIVO],[FECHA_CREACION_UTC]
                FROM [Persona] WHERE [PERSONA_ID]={created.Id}");
            var failure = await Assert.ThrowsAsync<SqlException>(() => migrator.MigrateAsync());
            Assert.Equal(51050, failure.Number);
            Assert.Equal(2, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM [Persona]").SingleAsync());
            Assert.DoesNotContain("20261201110000_CanonicalDocumentIdentity", await db.Database.GetAppliedMigrationsAsync());
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

}
