using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Entities;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerOrganizationModelTests
{
    [AuthSqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task Membresia_DosContextos_RechazaEscrituraObsoleta()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("Falta conexión de prueba"));
        var host = cs.DataSource.Trim().ToLowerInvariant();
        if (!(host is "localhost" or "." or "(local)" or "127.0.0.1" || host.StartsWith("localhost\\") || host.StartsWith(".\\")))
            throw new InvalidOperationException("Solo SQL Server local");
        cs.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
        var opts = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var setup = new AuthDbContext(opts);
        try
        {
            await setup.Database.MigrateAsync();
            Assert.False(setup.Database.HasPendingModelChanges());
            Assert.Empty(await setup.Database.GetPendingMigrationsAsync());
            var org = new Organizacion { Nombre = "Demo" };
            var user = new Usuario
            {
                Id = Guid.NewGuid(),
                NombreCompleto = "Usuario de prueba"
            };
            setup.Organizaciones.Add(org);
            setup.Users.Add(user);
            var member = new Membresia
            {
                OrganizacionId = org.Id,
                UsuarioId = user.Id,
                Permisos = "clientes.read"
            };
            setup.Membresias.Add(member);
            await setup.SaveChangesAsync();
            Assert.Equal(8, member.RowVersion.Length);
            await using var a = new AuthDbContext(opts);
            await using var b = new AuthDbContext(opts);
            var first = await a.Membresias.SingleAsync(m => m.OrganizacionId == org.Id && m.UsuarioId == user.Id);
            var second = await b.Membresias.SingleAsync(m => m.OrganizacionId == org.Id && m.UsuarioId == user.Id);
            var initialVersion = first.RowVersion.ToArray();
            first.Permisos = "clientes.read,cobros.read";
            await a.SaveChangesAsync();
            // Restore the original visible values: the token must still change (ABA).
            first.Permisos = "clientes.read";
            await a.SaveChangesAsync();
            Assert.False(initialVersion.SequenceEqual(first.RowVersion));
            second.Activa = false;
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
            var final = await setup.Membresias.AsNoTracking().SingleAsync(m => m.OrganizacionId == org.Id && m.UsuarioId == user.Id);
            Assert.True(final.Activa);
            Assert.Equal("clientes.read", final.Permisos);
            Assert.Equal(first.RowVersion, final.RowVersion);
        }
        finally
        {
            await setup.Database.EnsureDeletedAsync();
        }
    }

    [AuthSqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task MigracionesYConcurrencia_UsanSqlRealAislado()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("Falta conexión de prueba"));
        var host = cs.DataSource.Trim().ToLowerInvariant();
        if (!(host is "localhost" or "." or "(local)" or "127.0.0.1" || host.StartsWith("localhost\\") || host.StartsWith(".\\")))
            throw new InvalidOperationException("Solo SQL Server local");
        cs.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
        var opts = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var setup = new AuthDbContext(opts);
        try
        {
            await setup.Database.MigrateAsync();
            Assert.False(setup.Database.HasPendingModelChanges());
            var org = new Organizacion { Nombre = "Demo" };
            setup.Organizaciones.Add(org);
            await setup.SaveChangesAsync();
            Assert.Equal(8, org.RowVersion.Length);
            await using var a = new AuthDbContext(opts);
            await using var b = new AuthDbContext(opts);
            var first = await a.Organizaciones.SingleAsync(o => o.Id == org.Id);
            var second = await b.Organizaciones.SingleAsync(o => o.Id == org.Id);
            first.Nombre = "Cambio A";
            await a.SaveChangesAsync();
            second.Nombre = "Cambio B";
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
        }
        finally
        {
            await setup.Database.EnsureDeletedAsync();
        }
    }
}
