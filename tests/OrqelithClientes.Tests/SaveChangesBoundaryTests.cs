using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using OrqelithClientes.Core;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class SaveChangesBoundaryTests
{
    private static ClientesDbContext Create(ITenantScope scope) => new(
        new DbContextOptionsBuilder<ClientesDbContext>()
            .UseSqlServer("Server=localhost;Database=Unused;Integrated Security=true;TrustServerCertificate=true")
            .AddInterceptors(new RejectConnection()).Options,
        scope);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EverySaveOverloadRejectsMissingTenantBeforeDatabaseAccess(bool acceptChanges)
    {
        await using var db = Create(new DenyTenantScope());
        db.Personas.Add(new Persona());
        Assert.Throws<UnauthorizedAppException>(() => db.SaveChanges(acceptChanges));
        await Assert.ThrowsAsync<UnauthorizedAppException>(async () => await db.SaveChangesAsync(acceptChanges));
        Assert.Throws<UnauthorizedAppException>(() => db.SaveChanges());
        await Assert.ThrowsAsync<UnauthorizedAppException>(async () => await db.SaveChangesAsync());
    }

    [Fact]
    public async Task AttachedCrossTenantModificationIsRejectedBeforeDatabaseAccess()
    {
        await using var db = Create(TenantTestScope.Default);
        var person = new Persona { OrganizacionId = Guid.NewGuid() };
        db.Personas.Attach(person);
        db.Entry(person).Property(p => p.Nombres).CurrentValue = "Synthetic";
        db.Entry(person).Property(p => p.Nombres).IsModified = true;
        Assert.Throws<UnauthorizedAppException>(() => db.SaveChanges());
        await Assert.ThrowsAsync<UnauthorizedAppException>(async () => await db.SaveChangesAsync());
    }
    private sealed class RejectConnection : DbConnectionInterceptor
    {
        public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result) =>
            throw new InvalidOperationException("This test must never open a database connection.");
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(DbConnection connection, ConnectionEventData eventData,
            InterceptionResult result, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("This test must never open a database connection.");
    }
}
