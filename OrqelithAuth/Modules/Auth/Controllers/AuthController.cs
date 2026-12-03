using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System;
using System.Collections.Generic;
using System.Linq;
using OrqelithCommon.Security;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Auth.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _service;
    private readonly BrowserSessionTransport _transport;
    public AuthController(IAuthService service, BrowserSessionTransport transport)
    {
        _service = service;
        _transport = transport;
    }

    [HttpPost("register")]
    [EnableRateLimiting("auth-public")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<UsuarioDto>>> Register([FromBody] RegisterDto dto) =>
        Ok(ApiResponseDto<UsuarioDto>.Ok(await _service.RegisterAsync(dto)));

    [HttpPost("login")]
    [EnableRateLimiting("auth-public")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Login([FromBody] LoginDto dto)
    {
        var handle = _transport.ReadHandle(HttpContext);
        var result = await _service.LoginAsync(dto, HttpContext.TraceIdentifier);
        _transport.StartBrowserSession(HttpContext, handle);
        return Ok(ApiResponseDto<AuthResponseDto>.Ok(_transport.Write(HttpContext, handle, result)));
    }

    [HttpPost("refresh")]
    [EnableRateLimiting("auth-refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Refresh([FromBody] RefreshTokenDto dto)
    {
        var handle = _transport.ReadHandle(HttpContext);
        try
        {
            dto.BrowserAttempt = null; // Never trust metadata from JSON/body transport.
            if (handle is not null)
            {
                dto.RefreshToken = _transport.RequireRefresh(HttpContext, handle);
                dto.BrowserAttempt = _transport.ReadAttempt(HttpContext, handle);
            }
            if (string.IsNullOrWhiteSpace(dto.RefreshToken))
                return Unauthorized();
            return Ok(ApiResponseDto<AuthResponseDto>.Ok(_transport.Write(HttpContext, handle, await _service.RefreshAsync(dto))));
        }
        catch (UnauthorizedAppException exception)
        {
            _transport.Clear(HttpContext, handle);
            return Unauthorized(new ProblemDetails
            {
                Status = 401,
                Title = exception.Message,
                Detail = exception.Message
            });
        }
    }

    // Usado por Clientes y Cobros para revocación inmediata; jamás es público.
    [HttpGet("session/validate")]
    [Authorize]
    [ProducesResponseType(204)]
    public async Task<IActionResult> ValidateSession(CancellationToken ct = default)
    {
        var sessionId = User.FindFirst("sid")?.Value;
        var org = Guid.TryParse(User.FindFirst("org_id")?.Value, out var orgId) ? orgId : (Guid?)null;
        var mfa = User.HasClaim("amr", "mfa");
        var mfaDate = long.TryParse(User.FindFirst("mfa_ts")?.Value, out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds) : (DateTimeOffset?)null;
        if (!Guid.TryParse(sessionId, out var sid) ||
            !await _service.ValidateClaimsAsync(User.RequiredUserId(), sid, org,
                User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(x => x.Value),
                User.FindAll(Permissions.ClaimType).Select(x => x.Value), mfa, mfaDate,
                Guid.TryParse(User.FindFirst("ctx")?.Value, out var contextId) ? contextId : null, ct))
            return Unauthorized();
        return NoContent();
    }

    [HttpPost("contexto/{organizacionId:guid}")]
    [Authorize]
    [EnableRateLimiting("auth-context")]
    public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Contexto(Guid organizacionId)
    {
        if (!Guid.TryParse(User.FindFirst("sid")?.Value, out var sid))
            return Unauthorized();
        var handle = _transport.ReadHandle(HttpContext);
        var proof = handle is null ? null : _transport.RequireRefresh(HttpContext, handle);
        return Ok(ApiResponseDto<AuthResponseDto>.Ok(_transport.Write(HttpContext, handle, await _service.ChangeContextAsync(
            User.RequiredUserId(), sid, organizacionId, Guid.TryParse(User.FindFirst("ctx")?.Value, out var context) ? context : null, proof))));
    }

    [HttpPost("contexto/salir")]
    [Authorize]
    [EnableRateLimiting("auth-context")]
    public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> SalirContexto()
    {
        if (!Guid.TryParse(User.FindFirst("sid")?.Value, out var sid))
            return Unauthorized();
        var handle = _transport.ReadHandle(HttpContext);
        var proof = handle is null ? null : _transport.RequireRefresh(HttpContext, handle);
        return Ok(ApiResponseDto<AuthResponseDto>.Ok(_transport.Write(HttpContext, handle, await _service.ChangeContextAsync(User.RequiredUserId(), sid, null, Guid.TryParse(User.FindFirst("ctx")?.Value, out var context) ? context : null, proof))));
    }

    [HttpPost("session/activity")]
    [Authorize]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Activity()
    {
        if (!Guid.TryParse(User.FindFirst("sid")?.Value, out var sid))
            return Unauthorized();
        if (!await _service.TouchSessionAsync(User.RequiredUserId(), sid))
            return Unauthorized();
        return NoContent();
    }

    [HttpPost("sessions/buscar")]
    [Authorize]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<SesionDto>>>> SearchSessions([FromBody] SesionesListRequestDto request, System.Threading.CancellationToken ct) =>
        Ok(ApiResponseDto<IReadOnlyList<SesionDto>>.Ok(await _service.GetSessionsAsync(User.RequiredUserId(), request, ct)));

    [HttpPost("sessions")]
    [Authorize]
    public async Task<ActionResult<ApiResponseDto<PagedResponseDto<SesionDto>>>> Sessions(
        [FromBody] SesionesListRequestDto request, System.Threading.CancellationToken ct) =>
        Ok(ApiResponseDto<PagedResponseDto<SesionDto>>.Ok(
            await _service.PageSessionsAsync(User.RequiredUserId(), request, ct)));

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Logout()
    {
        if (!Guid.TryParse(User.FindFirst("sid")?.Value, out var sid))
            return Unauthorized();
        var handle = _transport.ReadHandle(HttpContext);
        await _service.LogoutSessionAsync(User.RequiredUserId(), sid);
        _transport.Clear(HttpContext, handle);
        return NoContent();
    }

    [HttpPost("logout-all")]
    [Authorize]
    [ProducesResponseType(204)]
    public async Task<IActionResult> LogoutAll()
    {
        var handle = _transport.ReadHandle(HttpContext);
        await _service.LogoutAllAsync(User.RequiredUserId());
        _transport.Clear(HttpContext, handle);
        return NoContent();
    }

    [HttpDelete("sessions/{sid:guid}")]
    [Authorize]
    [ProducesResponseType(204)]
    public async Task<IActionResult> RevokeSession(Guid sid)
    {
        var current = Guid.TryParse(User.FindFirst("sid")?.Value, out var currentSid) && currentSid == sid;
        var handle = current ? _transport.ReadHandle(HttpContext) : null;
        await _service.LogoutSessionAsync(User.RequiredUserId(), sid);
        if (current)
            _transport.Clear(HttpContext, handle);
        return NoContent();
    }

}
