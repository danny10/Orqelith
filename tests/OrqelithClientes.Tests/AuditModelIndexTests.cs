using Microsoft.EntityFrameworkCore;
using OrqelithClientes.Core;
using OrqelithCommon.Auditing;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class AuditModelIndexTests
{
    [Fact]
    public void AuditIndexRetainsPhysicalNameAndOrderedColumns()
    {
        using var db = new ClientesDbContext(new DbContextOptionsBuilder<ClientesDbContext>()
            .UseSqlServer("Server=localhost;Database=Unused;Integrated Security=true;TrustServerCertificate=true").Options);
        var entity = db.Model.FindEntityType(typeof(AuditRecord));
        Assert.NotNull(entity);
        var index = Assert.Single(entity!.GetIndexes(), i => i.GetDatabaseName() == "IX_AuditoriaOperaciones_ORG_FECHA_ID");
        Assert.Equal(new[] { nameof(AuditRecord.OrganizacionId), nameof(AuditRecord.FechaUtc), nameof(AuditRecord.Id) }, index.Properties.Select(p => p.Name));
    }
}
