using Orqelith.Tests.Shared;
using System;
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
using OrqelithCommon.Security;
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
        var builder = SqlTestDatabase.Create(raw, "OrqelithTenantTests_", SqlTestHost.BasicLoopback);
        var opts = new DbContextOptionsBuilder<ClientesDbContext>().UseSqlServer(builder.ConnectionString).Options;
        var orgA = new TenantTestScope(Guid.NewGuid());
        var orgB = new TenantTestScope(Guid.NewGuid());
        var person = new Persona
        {
            TipoDocumento = "CC",
            NumeroDocumento = "1001",
            TipoPersona = TipoPersona.Natural,
            Nombres = "Prueba",
            Apellidos = "A",
            Email = "a@test.local",
            PropietarioUsuarioId = Guid.NewGuid()
        };
        await using var setup = new ClientesDbContext(opts, orgA);
        try
        {
            Assert.False(setup.Database.HasPendingModelChanges());
            await setup.Database.MigrateAsync();
            Assert.NotEmpty(setup.Database.GetMigrations());
            Assert.Empty(await setup.Database.GetPendingMigrationsAsync());
            Assert.Equal(setup.Database.GetMigrations(), await setup.Database.GetAppliedMigrationsAsync());
            setup.Personas.Add(person);
            var legal = new Persona
            {
                TipoDocumento = "NIT",
                NumeroDocumento = "2002",
                TipoPersona = TipoPersona.Juridica,
                RazonSocial = "Empresa A",
                Email = "empresa-a@example.test",
                PropietarioUsuarioId = person.PropietarioUsuarioId
            };
            setup.Personas.Add(legal);
            setup.Empresas.Add(new Empresa
            {
                PersonaId = legal.Id,
                Persona = legal
            });
            await setup.SaveChangesAsync();
            await using var another = new ClientesDbContext(opts, orgB);
            Assert.Null(await another.Personas.SingleOrDefaultAsync(x => x.Id == person.Id));
            Assert.Empty(await another.Personas.ToListAsync());
            var owner = person.PropietarioUsuarioId!.Value;
            var persons = new PersonaRepository(another);
            var companies = new EmpresaRepository(another);
            Assert.Empty(await persons.GetAsync(new PersonasListRequestDto { Id = person.Id }, owner, true));
            await Assert.ThrowsAsync<NotFoundException>(() => new PersonaService(persons, new AllowModuleAdmissionForTest()).GetChargeReferenceAsync(person.Id, owner));
            Assert.Empty(await companies.GetDetailsAsync(new[] { legal.Id }, owner, true));
            Assert.Empty(await companies.GetAsync(new EmpresasListRequestDto(), owner, true));
            await Assert.ThrowsAsync<NotFoundException>(() => new PersonaService(persons, new AllowModuleAdmissionForTest()).UpdateAsync(person.Id,
                new UpdatePersonaDto
                {
                    RowVersion = person.RowVersion,
                    Nombres = "Intruso",
                    Apellidos = "Intento",
                    Email = "intruso@example.test"
                }, owner, true));
            var empresaRowVersion = (await setup.Empresas.SingleAsync(e => e.PersonaId == legal.Id)).RowVersion;
            await Assert.ThrowsAsync<NotFoundException>(() => new EmpresaService(companies, new AllowModuleAdmissionForTest()).UpdateAsync(legal.Id,
                new ActualizarEmpresaDto
                {
                    RowVersion = legal.RowVersion,
                    EmpresaRowVersion = empresaRowVersion,
                    RazonSocial = "Intruso",
                    Email = "intruso@example.test"
                }, owner, true));
            await using var noContext = new ClientesDbContext(opts, new DenyTenantScope());
            Assert.Empty(await noContext.Personas.ToListAsync());
            await using var same = new ClientesDbContext(opts, orgA);
            Assert.NotNull(await same.Personas.SingleOrDefaultAsync(x => x.Id == person.Id));
            var reference = await new PersonaService(new PersonaRepository(same), new AllowModuleAdmissionForTest()).GetChargeReferenceAsync(person.Id, Guid.NewGuid());
            Assert.Equal(person.Id, reference.Id);
            Assert.Equal("Prueba A", reference.NombreDisplay);
        }
        finally
        {
            await setup.Database.EnsureDeletedAsync();
        }
    }
}
