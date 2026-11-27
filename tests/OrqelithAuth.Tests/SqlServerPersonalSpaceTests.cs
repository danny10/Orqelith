using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Personal.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerPersonalSpaceTests
{
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task PersonalSpace_IsOwnerOnly_Unique_AndVersioned()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("Falta conexión de prueba"));
        var host = cs.DataSource.Trim().ToLowerInvariant();
        if (!(host is "localhost" or "." or "(local)" or "127.0.0.1" || host.StartsWith("localhost\\") || host.StartsWith(".\\")))
            throw new InvalidOperationException("Solo SQL Server local");
        cs.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
        var opts = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var db = new AuthDbContext(opts);
        try
        {
            await db.Database.MigrateAsync();
            Assert.False(db.Database.HasPendingModelChanges());
            var a = new Usuario
            {
                Id = Guid.NewGuid(),
                NombreCompleto = "A",
                UserName = "personal-a",
                NormalizedUserName = "PERSONAL-A",
                Activo = true,
                EmailConfirmed = true
            };
            var b = new Usuario
            {
                Id = Guid.NewGuid(),
                NombreCompleto = "B",
                UserName = "personal-b",
                NormalizedUserName = "PERSONAL-B",
                Activo = true,
                EmailConfirmed = true
            };
            db.Users.AddRange(a, b);
            await db.SaveChangesAsync();
            var service = new EspacioPersonalService(db);
            Assert.Null((await service.Consultar(a.Id, default)).Espacio);
            var created = Assert.IsType<OrqelithAuth.Modules.Personal.Dto.EspacioPersonalDto>((await service.Crear(a.Id, new("Mi espacio A"), default)).Espacio);
            Assert.Null((await service.Consultar(b.Id, default)).Espacio);
            await Assert.ThrowsAsync<NotFoundException>(() => service.Actualizar(b.Id, new(created.Version, "Ajeno"), default));
            await Assert.ThrowsAsync<ConflictException>(() => service.Crear(a.Id, new("Duplicado"), default));
            var updated = Assert.IsType<OrqelithAuth.Modules.Personal.Dto.EspacioPersonalDto>((await service.Actualizar(a.Id, new(created.Version, "Nuevo nombre"), default)).Espacio);
            Assert.NotEqual(created.Version, updated.Version);
            await Assert.ThrowsAsync<ConflictException>(() => service.Actualizar(a.Id, new(created.Version, "Anterior"), default));
            var other = Assert.IsType<OrqelithAuth.Modules.Personal.Dto.EspacioPersonalDto>((await service.Crear(b.Id, new("Mi espacio B"), default)).Espacio);
            Assert.NotEqual(created.Id, other.Id);
            b.Activo = false;
            await db.SaveChangesAsync();
            await Assert.ThrowsAsync<ForbiddenAppException>(() => service.Consultar(b.Id, default));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
