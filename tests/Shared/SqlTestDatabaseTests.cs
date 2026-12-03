using Xunit;

namespace Orqelith.Tests.Shared;

public sealed class SqlTestDatabaseTests
{
    [Theory]
    [InlineData("remote.example.test")]
    [InlineData("192.0.2.1")]
    [InlineData("localhost.example.test")]
    public void RejectsRemoteHostsWithoutOpeningConnection(string host) =>
        Assert.Throws<InvalidOperationException>(() => SqlTestDatabase.Create(
            $"Server={host};Database=master;Integrated Security=true", "OrqelithAuthTests_", SqlTestHost.LocalInstance));

    [Fact]
    public void NeverReusesProvidedCatalog()
    {
        const string input = "Server=localhost;Database=OrqelithAuthDb;Integrated Security=true";
        var first = SqlTestDatabase.Create(input, "OrqelithAuthTests_", SqlTestHost.LocalInstance);
        var second = SqlTestDatabase.Create(input, "OrqelithAuthTests_", SqlTestHost.LocalInstance);
        Assert.StartsWith("OrqelithAuthTests_", first.InitialCatalog);
        Assert.NotEqual(first.InitialCatalog, second.InitialCatalog);
        Assert.NotEqual("OrqelithAuthDb", first.InitialCatalog);
    }

    [Fact]
    public void StrictModePreservesMasterAndExactLocalhostRequirements()
    {
        Assert.Throws<InvalidOperationException>(() => SqlTestDatabase.Create("Server=localhost;Database=work", "OrqelithAuthTests_", SqlTestHost.LocalhostMaster));
        Assert.Throws<InvalidOperationException>(() => SqlTestDatabase.Create("Server=127.0.0.1;Database=master", "OrqelithAuthTests_", SqlTestHost.LocalhostMaster));
        Assert.StartsWith("OrqelithAuthTests_", SqlTestDatabase.Create("Server=localhost;Database=master", "OrqelithAuthTests_", SqlTestHost.LocalhostMaster).InitialCatalog);
    }

    [Fact]
    public void RejectsAttachedDatabaseAndUnknownPrefix()
    {
        Assert.Throws<InvalidOperationException>(() => SqlTestDatabase.Create("Server=localhost;AttachDbFilename=C:\\work.mdf", "OrqelithAuthTests_", SqlTestHost.LocalInstance));
        Assert.Throws<InvalidOperationException>(() => SqlTestDatabase.Create("Server=localhost;Database=master", "work", SqlTestHost.LocalInstance));
    }
}
