using System;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Auth.Services;

/// <summary>Refresh credentials are never returned to browser JavaScript. A random tab handle
/// selects a cookie; it is not a credential. Non-browser body transport is restricted to local development.</summary>
public sealed class BrowserSessionTransport(IHostEnvironment environment, IConfiguration configuration)
{
    public const string HandleHeader = "X-Orqelith-Session";
    public const string AttemptHeader = "X-Orqelith-Refresh-Attempt";
    private bool Development => environment.IsDevelopment();

    public string? ReadHandle(HttpContext context)
    {
        var request = context.Request;
        var origins = request.Headers["Origin"];
        var fetchSite = request.Headers["Sec-Fetch-Site"].ToString();
        if (fetchSite.Length > 0 && fetchSite != "same-origin" && fetchSite != "none")
            throw new ForbiddenAppException("Origen de solicitud no autorizado.");
        if (origins.Count > 0)
        {
            var configured = configuration.GetSection("BrowserSession:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
            var origin = origins.ToString();
            var ownOrigin = $"{request.Scheme}://{request.Host}";
            var local = Development && (origin == "http://localhost:4200" || origin == "http://127.0.0.1:4200");
            // In production only explicitly configured browser origins are accepted. Host headers are not an allowlist.
            if (origins.Count != 1 || !(local || (Development && origin == ownOrigin) || configured.Contains(origin, StringComparer.Ordinal)))
                throw new ForbiddenAppException("Origen de solicitud no autorizado.");
        }
        if (!request.Headers.TryGetValue(HandleHeader, out var raw))
        {
            if (Development && origins.Count == 0 && fetchSite.Length == 0 && configuration.GetValue("BrowserSession:AllowDevelopmentBody", true))
                return null;
            throw new ForbiddenAppException("Se requiere el contexto seguro del navegador.");
        }
        if (raw.Count != 1 || !Guid.TryParseExact(raw.ToString(), "N", out var handle) || handle == Guid.Empty)
            throw new ForbiddenAppException("Contexto de navegador inválido.");
        if (!Development && !request.IsHttps)
            throw new ForbiddenAppException("Se requiere HTTPS.");
        return handle.ToString("N");
    }

    private string Name(HttpContext context, string handle) =>
        (!Development || context.Request.IsHttps ? "__Host-" : "") + "OrqelithRefresh-" + handle;

    private CookieOptions Options(HttpContext context) => new()
    {
        HttpOnly = true,
        Secure = !Development || context.Request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        IsEssential = true
    };

    public string RequireRefresh(HttpContext context, string handle)
    {
        if (!context.Request.Cookies.TryGetValue(Name(context, handle), out var value) || string.IsNullOrWhiteSpace(value))
            throw new UnauthorizedAppException("Sesión vencida. Inicia sesión nuevamente.");
        return value;
    }

    private string ProofName(HttpContext context, string handle) =>
        (!Development || context.Request.IsHttps ? "__Host-" : "") + "OrqelithRefreshProof-" + handle;

    // A second, independent HttpOnly secret established at successful login.
    // A stolen old refresh token + public request id is insufficient to recover delivery.
    public void StartBrowserSession(HttpContext context, string? handle)
    {
        if (handle is null)
            return;
        var proof = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        context.Response.Cookies.Append(ProofName(context, handle), proof, Options(context));
    }

    public BrowserRefreshAttempt? ReadAttempt(HttpContext context, string handle)
    {
        // Old browser clients without an attempt header remain strictly single-use.
        if (!context.Request.Headers.TryGetValue(AttemptHeader, out var raw))
            return null;
        if (raw.Count != 1 || !Guid.TryParseExact(raw.ToString(), "N", out var id) || id == Guid.Empty)
            throw new ForbiddenAppException("Identificador de renovación inválido.");
        if (!context.Request.Cookies.TryGetValue(ProofName(context, handle), out var proof) ||
            proof.Length != 64 || !proof.All(Uri.IsHexDigit))
            throw new UnauthorizedAppException("Inicia sesión nuevamente por actualización de seguridad.");
        return new BrowserRefreshAttempt(handle, id.ToString("N"), proof.ToUpperInvariant());
    }

    public AuthResponseDto Write(HttpContext context, string? handle, AuthResponseDto result)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (handle is null)
            return result;
        var options = Options(context);
        // Browser lifetime is only a ceiling. SQL remains authoritative for idle and absolute limits.
        // Session cookies avoid persistence after closing the browser; no sliding MaxAge is issued.
        context.Response.Cookies.Append(Name(context, handle), result.RefreshToken, options);
        return result with
        {
            RefreshToken = string.Empty
        };
    }

    public void Clear(HttpContext context, string? handle)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (handle is not null)
        {
            context.Response.Cookies.Delete(Name(context, handle), Options(context));
            context.Response.Cookies.Delete(ProofName(context, handle), Options(context));
        }
    }
}
