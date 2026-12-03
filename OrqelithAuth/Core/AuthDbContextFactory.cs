using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OrqelithAuth.Core;

public sealed class AuthDbContextFactory : IDesignTimeDbContextFactory<AuthDbContext>
{
    public AuthDbContext CreateDbContext(string[] args)
    {
        // El diseño del modelo no necesita conectarse a SQL Server.
        // Para aplicar migraciones, configurar la variable de entorno propia del servicio.
        var connection = Environment.GetEnvironmentVariable("TRAMAVIREL_AUTH_DB_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost;Database=OrqelithAuthDb;Integrated Security=True;TrustServerCertificate=True;";
        var options = new DbContextOptionsBuilder<AuthDbContext>()
            .UseSqlServer(connection, sql => sql.CommandTimeout(60)).Options;
        return new AuthDbContext(options);
    }
}
