using System;
using System.Security.Claims;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Auth.Controllers;

namespace OrqelithAuth.Modules.Password.Services;

public interface IPasswordService
{
    void Validate(ChangePasswordDto dto);
    Task<PasswordChangeOutcome> ChangeAsync(ChangePasswordDto dto, ClaimsPrincipal actor, string trace);
}
