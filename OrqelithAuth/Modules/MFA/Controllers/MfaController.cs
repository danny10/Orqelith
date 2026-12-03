using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.MFA.Services;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Auth.Controllers;

[ApiController]
[Route("api/auth/mfa")]
[Authorize]
[EnableRateLimiting("auth-public")]
public sealed class MfaController(IMfaService service, BrowserSessionTransport transport) : ControllerBase
{
    [HttpPost("setup")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(MfaSetupResponseDto), 200)]
    public async Task<IActionResult> Setup(MfaSetupDto dto) =>
        Ok(await service.SetupAsync(User.RequiredUserId(), dto));

    [HttpPost("enable")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Enable(MfaCodeDto dto)
    {
        var handle = transport.ReadHandle(HttpContext);
        if (handle is not null)
            transport.RequireRefresh(HttpContext, handle);
        await service.EnableAsync(User.RequiredUserId(), dto, HttpContext.TraceIdentifier);
        transport.Clear(HttpContext, handle);
        return NoContent();
    }

    [HttpPost("recovery-codes")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(MfaRecoveryCodesResponseDto), 200)]
    public async Task<IActionResult> RecoveryCodes(MfaRecoveryCodesRequestDto dto)
    {
        var handle = transport.ReadHandle(HttpContext);
        if (handle is not null)
            transport.RequireRefresh(HttpContext, handle);
        return Ok(await service.GenerateRecoveryCodesAsync(User.RequiredUserId(), dto, HttpContext.TraceIdentifier));
    }

    [HttpPost("disable")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Disable(MfaDisableDto dto)
    {
        var handle = transport.ReadHandle(HttpContext);
        if (handle is not null)
            transport.RequireRefresh(HttpContext, handle);
        await service.DisableAsync(User.RequiredUserId(), dto, HttpContext.TraceIdentifier);
        transport.Clear(HttpContext, handle);
        return NoContent();
    }
}
