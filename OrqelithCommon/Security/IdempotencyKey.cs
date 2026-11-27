using System;
using OrqelithCommon.Exceptions;

namespace OrqelithCommon.Security;

public static class IdempotencyKey
{
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 128 ||
            !Guid.TryParse(value, out var key) || key == Guid.Empty)
            throw new BusinessException("Idempotency-Key debe ser un UUID válido, no vacío, de máximo 128 caracteres.");

        return key.ToString("D");
    }
}
