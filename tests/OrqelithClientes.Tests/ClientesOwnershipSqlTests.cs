using Orqelith.Tests.Shared;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithClientes.Core;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Repository;
using OrqelithClientes.Modules.Personas.Services;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Empresas.Entities;
using OrqelithClientes.Modules.Empresas.Repository;
using OrqelithClientes.Modules.Empresas.Services;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Contracts.Clientes;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class ClientesSqlFactAttribute : FactAttribute
{
    public ClientesSqlFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("ORQELITH_ENABLE_SQL_TESTS") != "1")
            Skip = "SQL aislado solo mediante opt-in ORQELITH_ENABLE_SQL_TESTS=1.";
    }
}

public sealed class ClientesOwnershipSqlTests
{
    [ClientesSqlFact]
    [Trait("Category", "SqlServer")]
    public async Task DosUsuarios_NoPuedenConsultarNiEditarDatosAjenos()
    {
        var raw = Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("Falta ORQELITH_TEST_SQL_CONNECTION.");
        var csb = SqlTestDatabase.Create(raw, "OrqelithClientesTests_", SqlTestHost.LocalInstance);
        csb.ApplicationName = "Orqelith_Clientes_Aislamiento_xUnit";
        var opts = new DbContextOptionsBuilder<ClientesDbContext>().UseSqlServer(csb.ConnectionString).Options;
        var owner = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        var natural = new Persona
        {
            PropietarioUsuarioId = owner,
            TipoPersona = TipoPersona.Natural,
            TipoDocumento = "CC",
            NumeroDocumento = "123",
            Nombres = "Ana",
            Apellidos = "Soto",
            Email = "ana@demo.local"
        };
        var sameDoc = new Persona
        {
            PropietarioUsuarioId = stranger,
            TipoPersona = TipoPersona.Natural,
            TipoDocumento = "CC",
            NumeroDocumento = "124",
            Nombres = "Otra",
            Apellidos = "Persona",
            Email = "otra@demo.local"
        };
        var legacy = new Persona
        {
            TipoPersona = TipoPersona.Natural,
            TipoDocumento = "CC",
            NumeroDocumento = "999",
            Nombres = "Antiguo",
            Apellidos = "Sin dueño",
            Email = "old@demo.local"
        };
        var company = new Persona
        {
            PropietarioUsuarioId = owner,
            TipoPersona = TipoPersona.Juridica,
            TipoDocumento = "NIT",
            NumeroDocumento = "9001",
            RazonSocial = "Prueba SAS",
            Email = "empresa@demo.local"
        };
        try
        {
            await using (var setup = new ClientesDbContext(opts, TenantTestScope.Default))
            {
                Assert.False(setup.Database.HasPendingModelChanges());
                await setup.Database.MigrateAsync();
                Assert.NotEmpty(setup.Database.GetMigrations());
                Assert.Empty(await setup.Database.GetPendingMigrationsAsync());
                Assert.Equal(setup.Database.GetMigrations(), await setup.Database.GetAppliedMigrationsAsync());
            }

            await using (var db = new ClientesDbContext(opts, TenantTestScope.Default))
            {
                db.Personas.AddRange(natural, sameDoc, company, legacy);
                db.Empresas.Add(new Empresa
                {
                    PersonaId = company.Id,
                    Persona = company
                });
                await db.SaveChangesAsync();
                // Simula un registro pre-migración que no tiene organización asignada.
                await db.Personas.Where(p => p.Id == legacy.Id)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.OrganizacionId, (Guid?)null));
            }
            await using var query = new ClientesDbContext(opts, TenantTestScope.Default);
            var persons = new PersonaRepository(query);
            var companies = new EmpresaRepository(query);
            using var canceled = new CancellationTokenSource();
            canceled.Cancel();
            var token = canceled.Token;
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => persons.GetAsync(new PersonasListRequestDto { Id = natural.Id }, owner, false, cancellationToken: token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => persons.PageAsync(new PersonasListRequestDto(), owner, false, token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => companies.GetAsync(new EmpresasListRequestDto { Id = company.Id }, owner, false, cancellationToken: token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => companies.GetDetailsAsync(new[] { company.Id }, owner, false, cancellationToken: token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => companies.PageAsync(new EmpresasListRequestDto(), owner, false, token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => companies.GetDetailsAsync(new[] { company.Id }, owner, false, cancellationToken: token));
            Assert.Empty(await persons.GetAsync(new PersonasListRequestDto { Id = natural.Id }, stranger, false));
            Assert.Empty(await persons.GetAsync(new PersonasListRequestDto { Id = legacy.Id }, stranger, false));
            Assert.Empty(await persons.GetAsync(new PersonasListRequestDto { Id = legacy.Id }, owner, false));
            Assert.Single(await persons.GetAsync(new PersonasListRequestDto { Id = natural.Id }, owner, false));
            Assert.Single(await persons.GetAsync(new PersonasListRequestDto { Id = natural.Id }, stranger, true));
            Assert.Empty(await persons.GetAsync(new PersonasListRequestDto { Id = legacy.Id }, stranger, true));
            Assert.Equal(3, (await persons.GetAsync(new PersonasListRequestDto { Tipo = null }, stranger, true)).Count);
            Assert.Single(await persons.GetAsync(new PersonasListRequestDto { Tipo = TipoPersona.Natural }, owner, false));
            Assert.Single(await persons.GetAsync(new PersonasListRequestDto { Tipo = TipoPersona.Natural }, stranger, false));
            Assert.Empty(await companies.GetAsync(new EmpresasListRequestDto { Id = company.Id }, stranger, false));
            Assert.Empty(await companies.GetDetailsAsync(new[] { company.Id }, stranger, false));
            Assert.Empty(await companies.GetAsync(new EmpresasListRequestDto(), stranger, false));
            Assert.Single(await companies.GetAsync(new EmpresasListRequestDto { Id = company.Id }, owner, false));
            Assert.Single(await companies.GetAsync(new EmpresasListRequestDto { Id = company.Id }, stranger, true));
            Assert.Single(await companies.GetDetailsAsync(new[] { company.Id }, stranger, true));
            Assert.Single(await companies.GetAsync(new EmpresasListRequestDto(), stranger, true));
            Assert.False(await persons.ExistsDocumentoAsync("CC", "123", Guid.NewGuid()));
            var personaService = new PersonaService(persons, new AllowModuleAdmissionForTest());
            await Assert.ThrowsAsync<NotFoundException>(() => personaService.UpdateAsync(natural.Id,
                new UpdatePersonaDto
                {
                    RowVersion = new byte[8],
                    Nombres = "Intruso",
                    Apellidos = "Intento",
                    Email = "intruso@demo.local"
                }, stranger, false));
            var empresaService = new EmpresaService(companies, new AllowModuleAdmissionForTest());
            await Assert.ThrowsAsync<NotFoundException>(() => empresaService.UpdateAsync(company.Id,
                new ActualizarEmpresaDto
                {
                    RowVersion = new byte[8],
                    EmpresaRowVersion = new byte[8],
                    RazonSocial = "Empresa intrusa",
                    Email = "intruso@demo.local",
                    Pais = "Colombia"
                }, stranger, false));
            Assert.Equal("Ana", (await persons.GetAsync(new PersonasListRequestDto { Id = natural.Id }, owner, false)).Single().Nombres);
            Assert.Equal("Prueba SAS", (await companies.GetAsync(new EmpresasListRequestDto { Id = company.Id }, owner, false)).Single().RazonSocial);
            // El administrador puede actualizar registros ajenos; el operador no.
            var adminPersona = await personaService.UpdateAsync(natural.Id,
                new UpdatePersonaDto
                {
                    RowVersion = (await persons.GetAsync(new PersonasListRequestDto { Id = natural.Id }, owner, false)).Single().RowVersion,
                    Nombres = "Ana",
                    Apellidos = "Actualizada",
                    Email = "ana@demo.local",
                    Pais = "Colombia"
                },
                stranger, true);
            Assert.Equal("Actualizada", adminPersona.Apellidos);
            var adminEmpresa = await empresaService.UpdateAsync(company.Id,
                new ActualizarEmpresaDto
                {
                    RowVersion = (await companies.GetAsync(new EmpresasListRequestDto { Id = company.Id }, owner, false)).Single().RowVersion,
                    EmpresaRowVersion = (await companies.GetDetailsAsync(new[] { company.Id }, owner, false)).Single().RowVersion,
                    RazonSocial = "Prueba SAS admin",
                    Email = "empresa@demo.local",
                    Pais = "Colombia"
                },
                stranger, true);
            Assert.Equal("Prueba SAS admin", adminEmpresa.RazonSocial);
        }
        finally
        {
            await using var cleanup = new ClientesDbContext(opts, TenantTestScope.Default);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }
}
