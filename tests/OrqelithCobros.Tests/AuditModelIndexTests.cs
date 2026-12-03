using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Core;
using OrqelithCommon.Auditing;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class AuditModelIndexTests
{
    [Fact]
    public void AuditIndexRetainsPhysicalNameAndOrderedColumns()
    {
        using var db = new CobrosDbContext(new DbContextOptionsBuilder<CobrosDbContext>()
            .UseSqlServer("Server=localhost;Database=Unused;Integrated Security=true;TrustServerCertificate=true").Options);
        var entity = db.Model.FindEntityType(typeof(AuditRecord));
        Assert.NotNull(entity);
        var index = Assert.Single(entity!.GetIndexes(), i => i.GetDatabaseName() == "IX_AuditoriaOperaciones_ORG_FECHA_ID");
        Assert.Equal(new[] { nameof(AuditRecord.OrganizacionId), nameof(AuditRecord.FechaUtc), nameof(AuditRecord.Id) }, index.Properties.Select(p => p.Name));
    }
}
