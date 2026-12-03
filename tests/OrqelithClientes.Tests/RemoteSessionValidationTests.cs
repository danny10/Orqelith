using System.Net;
using System.Text.Json;
using Orqelith.Tests.Shared;
using OrqelithClientes.Modules.Personas.Controllers;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class RemoteSessionValidationTests
{
    [Theory]
    [InlineData(HttpStatusCode.NoContent, HttpStatusCode.NoContent)]
    [InlineData(HttpStatusCode.OK, HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound, HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.InternalServerError, HttpStatusCode.ServiceUnavailable)]
    public async Task OnlyExplicitNoContentFromAuthPermitsOperation(HttpStatusCode authStatus, HttpStatusCode expected)
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(PersonasController), remote: true);
        host.AuthReply.Status = authStatus;
        using var response = await host.SendAsync(HttpMethod.Get, "/test/protected", host.Token());
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(1, host.AuthReply.Calls);
        if (expected == HttpStatusCode.ServiceUnavailable)
        {
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(503, problem.RootElement.GetProperty("status").GetInt32());
            Assert.True(response.Headers.CacheControl?.NoStore == true);
        }
    }

    [Fact]
    public async Task SameTokenIsRevalidatedAndRevokedImmediately()
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(PersonasController), remote: true);
        var token = host.Token();
        using var first = await host.SendAsync(HttpMethod.Get, "/test/protected", token);
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        host.AuthReply.Status = HttpStatusCode.Unauthorized;
        using var second = await host.SendAsync(HttpMethod.Get, "/test/protected", token);
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
        Assert.Equal(2, host.AuthReply.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NetworkFailureAndTimeoutFailClosed(bool timeout)
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(PersonasController), remote: true);
        host.AuthReply.Timeout = timeout;
        host.AuthReply.Unavailable = !timeout;
        using var response = await host.SendAsync(HttpMethod.Get, "/test/protected", host.Token());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(1, host.AuthReply.Calls);
    }

    [Fact]
    public async Task AbsentOrLimitedIdentityNeverCallsAuth()
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(PersonasController), remote: true);
        using var absent = await host.SendAsync(HttpMethod.Get, "/test/protected");
        using var missingSid = await host.SendAsync(HttpMethod.Get, "/test/protected", host.Token(includeSid: false));
        using var limited = await host.SendAsync(HttpMethod.Get, "/test/protected", host.Token(limited: true));
        Assert.Equal(HttpStatusCode.Unauthorized, absent.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, missingSid.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, limited.StatusCode);
        Assert.Equal(0, host.AuthReply.Calls);
    }
}
