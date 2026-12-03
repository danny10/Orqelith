using System.ComponentModel.DataAnnotations;

namespace OrqelithAuth.Modules.Auth.Controllers;

public sealed record MfaSetupDto([param: Required] string Password);
public sealed record MfaCodeDto([param: Required, RegularExpression("^[0-9]{6}$")] string Codigo);
public sealed record MfaDisableDto([param: Required] string Password,
    [param: Required, RegularExpression("^[0-9]{6}$")] string Codigo);
public sealed record MfaSetupResponseDto(string? Secret, string Algoritmo, int IntervaloSegundos);

public sealed record MfaRecoveryCodesRequestDto([param: Required] string Password,
    [param: Required, RegularExpression("^[0-9]{6}$")] string Codigo);
public sealed record MfaRecoveryCodesResponseDto(string[] Codigos);
