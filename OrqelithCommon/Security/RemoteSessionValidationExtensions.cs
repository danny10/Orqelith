using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using OrqelithCommon.Realtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace OrqelithCommon.Security;

/// <summary>
/// Verificación sin caché de sesiones de acceso para todos los servicios de negocio.
/// Fail closed: sin Auth disponible no se autoriza ninguna operación autenticada.
/// La verificación online permite revocar JWT inmediatamente tras un logout.
/// </summary>
public static class RemoteSessionValidationExtensions
{
    private static readonly object DependencyUnavailable = new();

    public static IServiceCollection AddOrqelithRemoteSessionValidation(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var address = configuration["Auth:BaseUrl"];
        if (string.IsNullOrWhiteSpace(address) && environment.IsDevelopment())
            address = "http://localhost:5101/";
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri))
            throw new InvalidOperationException("Configure Auth:BaseUrl con una URL absoluta válida.");

        var dockerHttp = environment.IsDevelopment() &&
            configuration.GetValue<bool>("Auth:AllowDockerHttpInDevelopment") &&
            uri.Scheme == Uri.UriSchemeHttp &&
            string.Equals(uri.Host, "auth", StringComparison.OrdinalIgnoreCase) && uri.Port == 8080;
        var localHttp = environment.IsDevelopment() && uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp;
        if (uri.Scheme != Uri.UriSchemeHttps && !localHttp && !dockerHttp)
            throw new InvalidOperationException("Auth:BaseUrl debe usar HTTPS fuera de localhost/Docker Development.");

        services.AddHttpClient("orqelith-auth-sessions", http =>
        {
            http.BaseAddress = uri;
            http.Timeout = TimeSpan.FromSeconds(5);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

        services.AddScoped<IModuleAdmission, RemoteModuleAdmission>();
        services.AddScoped<IBranchAssignmentScope, RemoteBranchAssignmentScope>();

        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, jwt =>
        {
            jwt.Events = new JwtBearerEvents
            {
                OnMessageReceived = RealtimeTokenReader.OnMessageReceived,
                OnChallenge = async context =>
                {
                    if (!context.HttpContext.Items.ContainsKey(DependencyUnavailable))
                        return;
                    context.HandleResponse();
                    context.Response.Headers.CacheControl = "no-store";
                    await Results.Problem(statusCode: 503, title: "Validación de sesión no disponible",
                        detail: "No fue posible validar la sesión temporalmente. Intenta más tarde.").ExecuteAsync(context.HttpContext);
                },
                OnTokenValidated = async context =>
                {
                    if (PasswordChangeRestriction.IsRequired(context.Principal))
                    {
                        context.Fail("Cambio de contraseña pendiente.");
                        return;
                    }
                    var sid = context.Principal?.FindFirst("sid")?.Value;
                    var subject = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    if (!Guid.TryParse(sid, out _) || !Guid.TryParse(subject, out _))
                    {
                        context.Fail("La identidad o sesión no es válida.");
                        return;
                    }
                    var token = RealtimeTokenReader.Read(context.HttpContext.Request);
                    if (string.IsNullOrWhiteSpace(token))
                    {
                        context.Fail("Falta token Bearer.");
                        return;
                    }
                    var clients = context.HttpContext.RequestServices.GetRequiredService<IHttpClientFactory>();
                    var client = clients.CreateClient("orqelith-auth-sessions");
                    using var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/session/validate");
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    try
                    {
                        using var response = await client.SendAsync(request,
                            HttpCompletionOption.ResponseHeadersRead, context.HttpContext.RequestAborted);
                        if (response.StatusCode != HttpStatusCode.NoContent)
                        {
                            // Only an explicit auth rejection is evidence that the session is invalid.
                            if (response.StatusCode is not (HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden))
                                context.HttpContext.Items[DependencyUnavailable] = true;
                            context.Fail("No fue posible validar la sesión.");
                        }
                    }
                    catch (OperationCanceledException) when (context.HttpContext.RequestAborted.IsCancellationRequested)
                    {
                        context.Fail("Solicitud cancelada.");
                    }
                    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                    {
                        context.HttpContext.Items[DependencyUnavailable] = true;
                        context.Fail("No fue posible validar la sesión con Auth.");
                    }
                }
            };
        });
        return services;
    }
}
