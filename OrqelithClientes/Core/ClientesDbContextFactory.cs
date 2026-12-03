using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OrqelithClientes.Core;

public sealed class ClientesDbContextFactory : IDesignTimeDbContextFactory<ClientesDbContext>
{
    public ClientesDbContext CreateDbContext(string[] args)
    {
        // El diseño del modelo no necesita conectarse a SQL Server.
        // Para aplicar migraciones, configurar la variable de entorno propia del servicio.
        var connection = Environment.GetEnvironmentVariable("TRAMAVIREL_CLIENTES_DB_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost;Database=OrqelithClientesDb;Integrated Security=True;TrustServerCertificate=True;";
        var options = new DbContextOptionsBuilder<ClientesDbContext>()
            .UseSqlServer(connection, sql => sql.CommandTimeout(60)).Options;
        return new ClientesDbContext(options);
    }
}
