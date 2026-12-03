using System;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Auth.Controllers;

namespace OrqelithAuth.Modules.EmailSecurity.Services;

public interface IEmailSecurityService
{
    Task<bool> SendConfirmationAsync(Guid userId);
    Task ConfirmAsync(EmailVerifyDto dto);
    Task RequestResetAsync(ResetRequestDto dto);
    Task ResetAsync(ResetConfirmDto dto);
}
