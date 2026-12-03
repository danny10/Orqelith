using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Extensions;
using OrqelithCommon.Middlewares;
using OrqelithCommon.Security;
using OrqelithCommon.Realtime;
using Xunit;

namespace Orqelith.Tests.Shared;

// This host uses the real shared middleware and selected MVC application part, but never runs
// the production Program, registers a DbContext, sends mail, or calls an external Auth service.
internal sealed class IsolatedHttpHost : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly string _key;
    internal HttpClient Client
    {
        get;
    }
    internal SessionReply AuthReply
    {
        get;
    }

    private IsolatedHttpHost(WebApplication app, HttpClient client, string key, SessionReply reply)
    {
        _app = app;
        Client = client;
        _key = key;
        AuthReply = reply;
    }

    internal static async Task<IsolatedHttpHost> StartAsync(Type controller, bool remote, int permitLimit = 100,
        Action<IServiceCollection>? configure = null, string? realtimeService = null)
    {
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = Array.Empty<string>(),
            EnvironmentName = "Development"
        });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "isolated-tests",
            ["Jwt:Audience"] = "isolated-tests-api",
            ["Jwt:Key"] = key,
            ["Jwt:AccessTokenMinutes"] = "15",
            ["Auth:BaseUrl"] = "https://auth.example.test/",
            ["RateLimit:GeneralEnabled"] = "true",
            ["RateLimit:GeneralPermitLimit"] = permitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["RateLimit:GeneralWindowSeconds"] = "3600"
        });
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        builder.Services.AddControllers().AddApplicationPart(controller.Assembly);
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddOrqelithJwt(builder.Configuration);
        builder.Services.AddOrqelithApiRateLimit(builder.Configuration);
        builder.Services.AddOrqelithAngularCors(builder.Configuration, builder.Environment);
        // Needed for the existing Auth action metadata. The general limiter is tested separately.
        builder.Services.AddRateLimiter(options =>
        {
            foreach (var name in new[] { "auth-public", "auth-refresh", "auth-context" })
                options.AddFixedWindowLimiter(name, limiter =>
                {
                    limiter.PermitLimit = 100;
                    limiter.Window = TimeSpan.FromMinutes(1);
                });
        });
        var reply = new SessionReply();
        if (remote)
        {
            builder.Services.AddOrqelithRemoteSessionValidation(builder.Configuration, builder.Environment);
            builder.Services.AddHttpClient("orqelith-auth-sessions").ConfigurePrimaryHttpMessageHandler(() => reply);
        }
        if (realtimeService is not null)
        {
            if (!remote)
                throw new ArgumentException("Realtime requires remote session validation.");
            builder.Services.AddOrqelithTenantRealtime(realtimeService);
        }
        configure?.Invoke(builder.Services);
        var app = builder.Build();
        try
        {
            app.UseOrqelithHttpsBoundary(builder.Configuration);
            app.UseOrqelithProtectedApi(useAngularCors: true);
            app.MapControllers();
            if (realtimeService is not null)
                app.MapHub<TenantChangesHub>("/hubs/tenant", options => options.CloseOnAuthenticationExpiration = true);
            app.MapGet("/test/protected", () => Results.NoContent()).RequireAuthorization(Permissions.CobrosRead);
            app.MapGet("/test/conflict", Conflict).RequireAuthorization();
            app.MapGet("/test/public", () => Results.Ok()).AllowAnonymous();
            app.MapGet("/api/test/public", () => Results.Ok()).AllowAnonymous();
            using var startTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            await app.StartAsync(startTimeout.Token);
            var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            var client = new HttpClient(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false })
            {
                BaseAddress = new Uri(address),
                Timeout = TimeSpan.FromSeconds(15)
            };
            return new IsolatedHttpHost(app, client, key, reply);
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    private static IResult Conflict() => throw new ConflictException("Synthetic conflict.");

    internal string Token(string? permission = Permissions.CobrosRead, bool includeTenant = true,
        bool includeSid = true, bool limited = false, string role = Roles.Operador, Guid? organizationId = null, bool privilegedMfa = false)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new(ClaimTypes.Role, role) };
        if (includeSid)
            claims.Add(new Claim("sid", Guid.NewGuid().ToString()));
        if (includeTenant)
            claims.Add(new Claim("org_id", (organizationId ?? Guid.NewGuid()).ToString()));
        if (permission is not null)
            claims.Add(new Claim(Permissions.ClaimType, permission));
        if (limited)
            claims.Add(new Claim(PasswordChangeRestriction.Claim, "true"));
        var now = DateTime.UtcNow;
        if (role == Roles.AdministradorGlobal && privilegedMfa)
        {
            claims.Add(new Claim("amr", "mfa"));
            claims.Add(new Claim("mfa_ts", new DateTimeOffset(now).ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("isolated-tests", "isolated-tests-api",
            claims, now.AddMinutes(-1), now.AddMinutes(10), new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_key)), SecurityAlgorithms.HmacSha256)));
    }

    internal async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token = null, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return await Client.SendAsync(request);
    }

    internal async Task PublishAsync(Guid organizationId, string resource, Guid id, CancellationToken ct)
    {
        await using var scope = _app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ITenantChangePublisher>()
            .PublishAsync(organizationId, resource, "updated", id, ct);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        using var stopTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            await _app.StopAsync(stopTimeout.Token);
        }
        finally { await _app.DisposeAsync(); }
    }

    internal sealed class SessionReply : HttpMessageHandler
    {
        private int _calls;
        internal int Calls => Volatile.Read(ref _calls);
        internal HttpStatusCode Status { get; set; } = HttpStatusCode.NoContent;
        internal bool Unavailable
        {
            get; set;
        }
        internal bool Timeout
        {
            get; set;
        }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("/api/auth/session/validate", request.RequestUri!.AbsolutePath);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.False(string.IsNullOrWhiteSpace(request.Headers.Authorization?.Parameter));
            if (Unavailable)
                throw new HttpRequestException("Synthetic network failure.");
            if (Timeout)
                throw new TaskCanceledException("Synthetic timeout.");
            return Task.FromResult(new HttpResponseMessage(Status));
        }
    }
}
