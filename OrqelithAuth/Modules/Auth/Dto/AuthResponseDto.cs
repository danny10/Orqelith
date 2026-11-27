using System;
using System.Collections.Generic;

namespace OrqelithAuth.Modules.Auth.Dto;

public sealed record AuthResponseDto(
    Guid UserId, string Email, string AccessToken, DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken, IReadOnlyList<string> Roles, Guid? OrganizationId = null, string? OrganizationName = null,
    Guid? ContextId = null, bool CambioContrasenaPendiente = false, bool CuentaPersonal = false);
