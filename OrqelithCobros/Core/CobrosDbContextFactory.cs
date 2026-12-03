using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OrqelithCobros.Core;

public sealed class CobrosDbContextFactory : IDesignTimeDbContextFactory<CobrosDbContext>
{
    public CobrosDbContext CreateDbContext(string[] args)
    {
        // El diseño del modelo no necesita conectarse a SQL Server.
        // Para aplicar migraciones, configurar la variable de entorno propia del servicio.
        var connection = Environment.GetEnvironmentVariable("TRAMAVIREL_COBROS_DB_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost;Database=OrqelithCobrosDb;Integrated Security=True;TrustServerCertificate=True;";
        var options = new DbContextOptionsBuilder<CobrosDbContext>()
            .UseSqlServer(connection, sql => sql.CommandTimeout(60)).Options;
        return new CobrosDbContext(options);
    }
}
