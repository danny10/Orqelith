using Microsoft.Data.SqlClient;

namespace Orqelith.Tests.Shared;

internal enum SqlTestHost
{
    LocalInstance, BasicLoopback, LocalhostMaster
}

internal static class SqlTestDatabase
{
    internal static SqlConnectionStringBuilder Create(string raw, string prefix, SqlTestHost mode)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new InvalidOperationException("Falta conexión SQL de prueba.");
        var connection = new SqlConnectionStringBuilder(raw);
        var host = connection.DataSource.Trim();
        var local = mode switch
        {
            SqlTestHost.LocalhostMaster => string.Equals(connection.DataSource, "localhost", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(connection.InitialCatalog, "master", StringComparison.OrdinalIgnoreCase),
            SqlTestHost.BasicLoopback => connection.DataSource.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                connection.DataSource.Equals(".", StringComparison.OrdinalIgnoreCase) ||
                connection.DataSource.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase),
            SqlTestHost.LocalInstance => host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                host.Equals(".", StringComparison.OrdinalIgnoreCase) || host.Equals("(local)", StringComparison.OrdinalIgnoreCase) ||
                host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) || host.StartsWith(".\\", StringComparison.OrdinalIgnoreCase) ||
                host.StartsWith("localhost\\", StringComparison.OrdinalIgnoreCase),
            _ => false
        };
        if (!local || !string.IsNullOrWhiteSpace(connection.AttachDBFilename) ||
            !string.IsNullOrWhiteSpace(connection.FailoverPartner) || connection.UserInstance)
            throw new InvalidOperationException("Solo SQL local aislado sin archivos adjuntos ni failover.");
        if (prefix is not ("OrqelithAuthTests_" or "OrqelithClientesTests_" or "OrqelithCobrosTests_" or "OrqelithTenantTests_"))
            throw new InvalidOperationException("Prefijo de pruebas inválido.");
        connection.InitialCatalog = prefix + Guid.NewGuid().ToString("N");
        return connection;
    }
}
