using System.Net;
using System.Text.Json;
using Orqelith.Tests.Shared;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class HttpPipelineTests
{
    [Fact]
    public async Task ActualControllerRouteRejectsAnonymousAndMissingPermissionBeforeDataAccess()
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(OrqelithAuth.Modules.Auth.Controllers.AuthController), remote: false);
        using var anonymous = await host.SendAsync(HttpMethod.Post, "/api/organizaciones/listar", body: new
        {
            pagina = 1,
            tamanoPagina = 20
        });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var forbidden = await host.SendAsync(HttpMethod.Post, "/api/organizaciones/listar", host.Token(permission: null), new
        {
            pagina = 1,
            tamanoPagina = 20
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var success = await host.SendAsync(HttpMethod.Get, "/test/protected", host.Token());
        Assert.Equal(HttpStatusCode.NoContent, success.StatusCode);
        using var noTenant = await host.SendAsync(HttpMethod.Get, "/test/protected", host.Token(includeTenant: false));
        Assert.Equal(HttpStatusCode.Forbidden, noTenant.StatusCode);
    }

    [Fact]
    public async Task MiddlewareReturnsProblemDetailsAndRateLimit()
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(OrqelithAuth.Modules.Auth.Controllers.AuthController), remote: false, permitLimit: 2);
        using var conflict = await host.SendAsync(HttpMethod.Get, "/test/conflict", host.Token());
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        using var problem = JsonDocument.Parse(await conflict.Content.ReadAsStringAsync());
        Assert.Equal(409, problem.RootElement.GetProperty("status").GetInt32());
        Assert.True(problem.RootElement.TryGetProperty("traceId", out _));
        using var publicResponse = await host.SendAsync(HttpMethod.Get, "/test/public");
        Assert.Equal(HttpStatusCode.OK, publicResponse.StatusCode);
        using var rejected = await host.SendAsync(HttpMethod.Get, "/test/public");
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.NotNull(rejected.Headers.RetryAfter);
    }
    [Fact]
    public async Task CommonSecurityHeadersAndCorsUseExplicitOrigins()
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(OrqelithAuth.Modules.Auth.Controllers.AuthController), remote: false);
        using var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/test/public");
        allowed.Headers.Add("Origin", "http://localhost:4200");
        using var response = await host.Client.SendAsync(allowed);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("http://localhost:4200", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("true", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Credentials")));
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        Assert.Contains("frame-ancestors 'none'", Assert.Single(response.Headers.GetValues("Content-Security-Policy")));
        Assert.True(response.Headers.CacheControl?.NoStore == true);
        using var denied = new HttpRequestMessage(HttpMethod.Get, "/api/test/public");
        denied.Headers.Add("Origin", "https://untrusted.example.test");
        using var deniedResponse = await host.Client.SendAsync(denied);
        Assert.False(deniedResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
