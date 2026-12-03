using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Password.Services;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Auth.Controllers;

[ApiController, Authorize, Route("api/auth/password"), EnableRateLimiting("auth-public")]
public sealed class PasswordController(IPasswordService service, BrowserSessionTransport transport) : ControllerBase
{
    [HttpPost("change")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Change(ChangePasswordDto dto)
    {
        service.Validate(dto);
        var handle = transport.ReadHandle(HttpContext);
        var result = await service.ChangeAsync(dto, User, HttpContext.TraceIdentifier);
        switch (result)
        {
            case PasswordChangeOutcome.Unauthorized:
                return Unauthorized();
            case PasswordChangeOutcome.IncorrectPassword:
                return BadRequest(new ProblemDetails
                {
                    Status = 400,
                    Title = "La contraseña actual es incorrecta.",
                    Detail = "La contraseña actual es incorrecta."
                });
            case PasswordChangeOutcome.Locked:
                transport.Clear(HttpContext, handle);
                return Unauthorized(new ProblemDetails
                {
                    Status = 401,
                    Title = "Cuenta temporalmente bloqueada."
                });
            case PasswordChangeOutcome.Changed:
                transport.Clear(HttpContext, handle);
                return NoContent();
            default:
                throw new InvalidOperationException("Resultado de cambio de contraseña inválido.");
        }
    }
}
