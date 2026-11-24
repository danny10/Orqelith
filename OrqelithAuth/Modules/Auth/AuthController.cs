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

namespace OrqelithAuth.Modules.Auth.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _service;
    public AuthController(IAuthService service) => _service = service;

    [HttpPost("register")]
    [EnableRateLimiting("auth-public")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<UsuarioDto>>> Register([FromBody] RegisterDto dto) =>
        StatusCode(201, ApiResponseDto<UsuarioDto>.Ok(await _service.RegisterAsync(dto), "Usuario registrado"));

    [HttpPost("login")]
    [EnableRateLimiting("auth-public")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Login([FromBody] LoginDto dto) =>
        Ok(ApiResponseDto<AuthResponseDto>.Ok(await _service.LoginAsync(dto)));

    [HttpPost("refresh")]
    [EnableRateLimiting("auth-public")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Refresh([FromBody] RefreshTokenDto dto) =>
        Ok(ApiResponseDto<AuthResponseDto>.Ok(await _service.RefreshAsync(dto)));

    // Usado por Clientes y Cobros para revocación inmediata; jamás es público.
    [HttpGet("session/validate")]
    [Authorize]
    public async Task<IActionResult> ValidateSession()
    {
        var sessionId = User.FindFirst("sid")?.Value;
        var org = Guid.TryParse(User.FindFirst("org_id")?.Value, out var orgId) ? orgId : (Guid?)null;
        var mfa = User.HasClaim("amr", "mfa");
        var mfaDate = long.TryParse(User.FindFirst("mfa_ts")?.Value, out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds) : (DateTimeOffset?)null;
        if (!Guid.TryParse(sessionId, out var sid) ||
            !await _service.ValidateClaimsAsync(User.RequiredUserId(), sid, org,
                User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(x => x.Value),
                User.FindAll(Permissions.ClaimType).Select(x => x.Value), mfa, mfaDate))
            return Unauthorized();
        return NoContent();
    }

    [HttpPost("contexto/{organizacionId:guid}")]
    [Authorize]
    [EnableRateLimiting("auth-public")]
    public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Contexto(Guid organizacionId)
    {
        if (!Guid.TryParse(User.FindFirst("sid")?.Value, out var sid)) return Unauthorized();
        return Ok(ApiResponseDto<AuthResponseDto>.Ok(await _service.ChangeContextAsync(
            User.RequiredUserId(), sid, organizacionId)));
    }

    [HttpPost("session/activity")]
    [Authorize]
    public async Task<IActionResult> Activity()
    {
        if (!Guid.TryParse(User.FindFirst("sid")?.Value, out var sid)) return Unauthorized();
        if (!await _service.TouchSessionAsync(User.RequiredUserId(), sid)) return Unauthorized();
        return NoContent();
    }

    [HttpPost("sessions")]
    [Authorize]
    public async Task<ActionResult<ApiResponseDto<PagedResponseDto<SesionDto>>>> Sessions(
        [FromBody] SesionesListRequestDto request) =>
        Ok(ApiResponseDto<PagedResponseDto<SesionDto>>.Ok(
            await _service.PageSessionsAsync(User.RequiredUserId(), request)));

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        if (!Guid.TryParse(User.FindFirst("sid")?.Value, out var sid)) return Unauthorized();
        await _service.LogoutSessionAsync(User.RequiredUserId(), sid);
        return NoContent();
    }

    [HttpPost("logout-all")]
    [Authorize]
    public async Task<IActionResult> LogoutAll()
    {
        await _service.LogoutAllAsync(User.RequiredUserId());
        return NoContent();
    }

    [HttpDelete("sessions/{sid:guid}")]
    [Authorize]
    public async Task<IActionResult> RevokeSession(Guid sid)
    {
        await _service.LogoutSessionAsync(User.RequiredUserId(), sid);
        return NoContent();
    }

}
