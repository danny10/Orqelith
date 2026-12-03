using System;
using System.Net.Http;
using System.Collections.Generic;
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
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment,
        params string[] admissionCodes)
    {
        var address = configuration["Auth:BaseUrl"];
        if (string.IsNullOrWhiteSpace(address) && environment.IsDevelopment())
            address = "http://localhost:5101/";
        var uri = ServiceEndpoint.Validate(address, environment.IsDevelopment(),
            configuration.GetValue<bool>("Auth:AllowDockerHttpInDevelopment"), "auth", "Auth:BaseUrl");

        services.AddHttpClient("orqelith-auth-sessions", http =>
        {
            http.BaseAddress = uri;
            http.Timeout = TimeSpan.FromSeconds(5);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

        var allowedCodes = new HashSet<string>(admissionCodes, StringComparer.Ordinal);
        services.AddScoped<IModuleAdmission>(sp => new RemoteModuleAdmission(
            sp.GetRequiredService<IHttpContextAccessor>(), sp.GetRequiredService<IHttpClientFactory>(), allowedCodes));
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
                    try
                    {
                        var result = await TenantSessionValidator.ValidateAsync(clients, token, context.HttpContext.RequestAborted);
                        if (result == RemoteSessionResult.Active)
                            return;
                        if (result == RemoteSessionResult.Unavailable)
                            context.HttpContext.Items[DependencyUnavailable] = true;
                        context.Fail("No fue posible validar la sesión.");
                    }
                    catch (OperationCanceledException) when (context.HttpContext.RequestAborted.IsCancellationRequested)
                    {
                        context.Fail("Solicitud cancelada.");
                    }
                }
            };
        });
        return services;
    }
}
