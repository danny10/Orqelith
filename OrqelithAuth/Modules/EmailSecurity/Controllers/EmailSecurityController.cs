using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrqelithAuth.Modules.EmailSecurity.Services;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Auth.Controllers;

[ApiController]
[Route("api/auth/email")]
[EnableRateLimiting("auth-public")]
public sealed class EmailSecurityController(IEmailSecurityService service) : ControllerBase
{
    [Authorize]
    [HttpPost("enviar-confirmacion")]
    [ProducesResponseType(202)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> SendConfirmation() =>
        await service.SendConfirmationAsync(User.RequiredUserId()) ? Accepted() : NoContent();

    [AllowAnonymous]
    [HttpPost("confirmar")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Confirm(EmailVerifyDto dto)
    {
        await service.ConfirmAsync(dto);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("recuperacion/solicitar")]
    [ProducesResponseType(202)]
    public async Task<IActionResult> RequestReset(ResetRequestDto dto)
    {
        await service.RequestResetAsync(dto);
        return Accepted();
    }

    [AllowAnonymous]
    [HttpPost("recuperacion/confirmar")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Reset(ResetConfirmDto dto)
    {
        await service.ResetAsync(dto);
        return NoContent();
    }
}
