using Orqelith.Tests.Shared;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrqelithClientes.Core;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Empresas.Entities;
using OrqelithClientes.Modules.Empresas.Repository;
using OrqelithClientes.Modules.Empresas.Services;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Repository;
using OrqelithClientes.Modules.Personas.Services;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class ClientConcurrencySqlTests
{
    private static DbContextOptions<ClientesDbContext> Options()
    {
        var cs = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("Falta ORQELITH_TEST_SQL_CONNECTION."), "OrqelithClientesTests_", SqlTestHost.LocalInstance);
        cs.ApplicationName = "Orqelith_Clientes_Concurrencia_xUnit";
        return new DbContextOptionsBuilder<ClientesDbContext>().UseSqlServer(cs.ConnectionString).Options;
    }

    private static PersonaService Persons(ClientesDbContext db) => new(new PersonaRepository(db), new AllowModuleAdmissionForTest());
    private static EmpresaService Companies(ClientesDbContext db) => new(new EmpresaRepository(db), new AllowModuleAdmissionForTest());

    private static UpdatePersonaDto NaturalUpdate(byte[] version, string phone) => new()
    {
        RowVersion = version,
        Nombres = "Ana",
        Apellidos = "Demo",
        Email = "ana@example.test",
        Telefono = phone
    };

    private static ActualizarEmpresaDto CompanyUpdate(byte[] version, byte[]? detail, string name) => new()
    {
        RowVersion = version,
        EmpresaRowVersion = detail,
        RazonSocial = name,
        NombreComercial = name,
        Email = "empresa@example.test"
    };

    private static async Task MigrateAsync(ClientesDbContext db)
    {
        Assert.False(db.Database.HasPendingModelChanges());
        await db.Database.MigrateAsync();
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
    }

    [ClientesSqlFact, Trait("Category", "SqlServer")]
    public async Task TwoTrackedContextsCannotOverwritePersonAndAuditIsAtomic()
    {
        var options = Options();
        var owner = Guid.NewGuid();
        await using var setup = new ClientesDbContext(options, TenantTestScope.Default);
        try
        {
            await MigrateAsync(setup);
            var created = await Persons(setup).CreateAsync(new CreatePersonaDto
            {
                TipoPersona = TipoPersona.Natural,
                TipoDocumento = "CC",
                NumeroDocumento = "1001",
                Nombres = "Ana",
                Apellidos = "Demo",
                Email = "ana@example.test"
            }, owner);
            Assert.Equal(8, created.RowVersion.Length);
            await using var first = new ClientesDbContext(options, TenantTestScope.Default);
            await using var second = new ClientesDbContext(options, TenantTestScope.Default);
            var versionA = (await new PersonaRepository(first).GetAsync(new PersonasListRequestDto { Id = created.Id }, owner, false, tracked: true)).Single().RowVersion;
            var versionB = (await new PersonaRepository(second).GetAsync(new PersonasListRequestDto { Id = created.Id }, owner, false, tracked: true)).Single().RowVersion;
            Assert.Equal(versionA, versionB);
            var winner = await Persons(first).UpdateAsync(created.Id, NaturalUpdate(versionA, "3002222222"), owner, false);
            Assert.False(versionA.SequenceEqual(winner.RowVersion));
            // second still tracks the original row, so SaveChanges must reject the write in SQL.
            await Assert.ThrowsAsync<ConflictException>(() => Persons(second).UpdateAsync(created.Id, NaturalUpdate(versionB, "3003333333"), owner, false));
            await using var verify = new ClientesDbContext(options, TenantTestScope.Default);
            Assert.Equal("3002222222", ((await Persons(verify).GetAsync(new PersonasListRequestDto { Id = created.Id }, owner, false)).Single()).Telefono);
            Assert.Equal(1, await verify.AuditoriaOperaciones.CountAsync(a => a.RegistroId == created.Id && a.Operacion == "ACTUALIZAR"));
            var fresh = await Persons(verify).UpdateAsync(created.Id, NaturalUpdate(winner.RowVersion, "3004444444"), owner, false);
            Assert.Equal("3004444444", fresh.Telefono);
        }
        finally
        {
            await setup.Database.EnsureDeletedAsync();
        }
    }

    [ClientesSqlFact, Trait("Category", "SqlServer")]
    public async Task CompanyDetailConflictRollsBackPersonAndCrossEndpointEditsAreRejected()
    {
        var options = Options();
        var owner = Guid.NewGuid();
        await using var setup = new ClientesDbContext(options, TenantTestScope.Default);
        try
        {
            await MigrateAsync(setup);
            var created = await Companies(setup).CreateAsync(new CrearEmpresaDto
            {
                NumeroDocumento = "9001",
                RazonSocial = "Original",
                NombreComercial = "Original",
                Email = "empresa@example.test"
            }, owner);
            Assert.Equal(8, created.RowVersion.Length);
            Assert.Equal(8, created.EmpresaRowVersion!.Length);
            await using var stale = new ClientesDbContext(options, TenantTestScope.Default);
            var old = (await Companies(stale).GetAsync(new EmpresasListRequestDto { Id = created.Id }, owner, false)).Single();
            await new EmpresaRepository(stale).GetAsync(new EmpresasListRequestDto { Id = created.Id }, owner, false, tracked: true);
            await new EmpresaRepository(stale).GetDetailsAsync(new[] { created.Id }, owner, false, tracked: true);
            await using (var competitor = new ClientesDbContext(options, TenantTestScope.Default))
            {
                var detail = await competitor.Empresas.SingleAsync(e => e.PersonaId == created.Id);
                detail.NombreComercial = "Ganador";
                await competitor.SaveChangesAsync();
            }
            await Assert.ThrowsAsync<ConflictException>(() => Companies(stale).UpdateAsync(created.Id, CompanyUpdate(old.RowVersion, old.EmpresaRowVersion, "No guardar"), owner, false));
            await using var verify = new ClientesDbContext(options, TenantTestScope.Default);
            var current = (await Companies(verify).GetAsync(new EmpresasListRequestDto { Id = created.Id }, owner, false)).Single();
            Assert.Equal("Original", current.RazonSocial);
            Assert.Equal("Ganador", current.NombreComercial);
            Assert.Equal(old.RowVersion, current.RowVersion);
            Assert.False(old.EmpresaRowVersion!.SequenceEqual(current.EmpresaRowVersion!));
            Assert.Equal(1, await verify.AuditoriaOperaciones.CountAsync(a => a.RegistroId == created.Id && a.Operacion == "ACTUALIZAR"));
            await using (var personEditor = new ClientesDbContext(options, TenantTestScope.Default))
            {
                await Persons(personEditor).UpdateAsync(created.Id, new UpdatePersonaDto
                {
                    RowVersion = current.RowVersion,
                    RazonSocial = "Cambio desde Personas",
                    Email = "empresa@example.test"
                }, owner, false);
            }
            await using var companyEditor = new ClientesDbContext(options, TenantTestScope.Default);
            await Assert.ThrowsAsync<ConflictException>(() => Companies(companyEditor).UpdateAsync(created.Id, CompanyUpdate(current.RowVersion, current.EmpresaRowVersion, "No guardar"), owner, false));
            var after = (await Companies(companyEditor).GetAsync(new EmpresasListRequestDto { Id = created.Id }, owner, false)).Single();
            Assert.Equal("Cambio desde Personas", after.RazonSocial);
            Assert.Equal("Ganador", after.NombreComercial);
        }
        finally
        {
            await setup.Database.EnsureDeletedAsync();
        }
    }

    [ClientesSqlFact, Trait("Category", "SqlServer")]
    public async Task LegacyCompanyCanCreateDetailOnceAndMigrationPreservesExistingRows()
    {
        var options = Options();
        var owner = Guid.NewGuid();
        await using var setup = new ClientesDbContext(options, TenantTestScope.Default);
        try
        {
            await MigrateAsync(setup);
            var person = await Persons(setup).CreateAsync(new CreatePersonaDto
            {
                TipoPersona = TipoPersona.Juridica,
                TipoDocumento = "NIT",
                NumeroDocumento = "9002",
                RazonSocial = "Anterior",
                Email = "empresa@example.test"
            }, owner);
            // Roll back only the additive migration in this temporary database, then upgrade existing data.
            var migrator = setup.GetService<IMigrator>();
            await migrator.MigrateAsync("20261122010000_IndicesListadosYAuditoria");
            await migrator.MigrateAsync();
            await using var first = new ClientesDbContext(options, TenantTestScope.Default);
            await using var second = new ClientesDbContext(options, TenantTestScope.Default);
            var a = (await Companies(first).GetAsync(new EmpresasListRequestDto { Id = person.Id }, owner, false)).Single();
            var b = (await Companies(second).GetAsync(new EmpresasListRequestDto { Id = person.Id }, owner, false)).Single();
            Assert.Equal("Anterior", a.RazonSocial);
            Assert.Equal(8, a.RowVersion.Length);
            Assert.Null(a.EmpresaRowVersion);
            Assert.Null(b.EmpresaRowVersion);
            var winner = await Companies(first).UpdateAsync(person.Id, CompanyUpdate(a.RowVersion, null, "Ganador"), owner, false);
            Assert.Equal(8, winner.EmpresaRowVersion!.Length);
            await Assert.ThrowsAsync<ConflictException>(() => Companies(second).UpdateAsync(person.Id, CompanyUpdate(b.RowVersion, null, "Perdedor"), owner, false));
            await using var verify = new ClientesDbContext(options, TenantTestScope.Default);
            Assert.Equal("Ganador", ((await Companies(verify).GetAsync(new EmpresasListRequestDto { Id = person.Id }, owner, false)).Single()).RazonSocial);
            Assert.Single(await verify.Empresas.Where(e => e.PersonaId == person.Id).ToListAsync());
            Assert.Equal(1, await verify.AuditoriaOperaciones.CountAsync(audit => audit.RegistroId == person.Id && audit.TipoRegistro == "EMPRESA_CLIENTE" && audit.Operacion == "CREAR"));
        }
        finally
        {
            await setup.Database.EnsureDeletedAsync();
        }
    }
}
