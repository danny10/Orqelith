using System;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Auth.Controllers;

namespace OrqelithAuth.Modules.MFA.Services;

public interface IMfaService
{
    Task<MfaSetupResponseDto> SetupAsync(Guid id, MfaSetupDto dto);
    Task EnableAsync(Guid id, MfaCodeDto dto, string trace);
    Task<MfaRecoveryCodesResponseDto> GenerateRecoveryCodesAsync(Guid id, MfaRecoveryCodesRequestDto dto, string trace);
    Task DisableAsync(Guid id, MfaDisableDto dto, string trace);
}
