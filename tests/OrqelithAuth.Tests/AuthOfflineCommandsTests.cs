using Microsoft.AspNetCore.Builder;
using OrqelithAuth.Modules.Auth.Services;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class AuthOfflineCommandsTests
{
    [Fact]
    public async Task OrdinaryStartupDoesNotRunOfflineCommands()
    {
        await using var app = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" }).Build();
        Assert.False(await AuthOfflineCommands.RunIfRequestedAsync(app, new[] { "--urls", "http://localhost:5101" }, ""));
    }

    [Theory]
    [InlineData("--PROTECT-MFA-SECRETS")]
    [InlineData("--verify-mfa-secrets")]
    [InlineData("--dev-confirm-email")]
    public async Task DevelopmentOnlyCommandsRejectProductionBeforeAccessingDatabase(string command)
    {
        await using var app = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" }).Build();
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            AuthOfflineCommands.RunIfRequestedAsync(app, new[] { command }, ""));
        Assert.Contains("Development", error.Message);
    }
}
