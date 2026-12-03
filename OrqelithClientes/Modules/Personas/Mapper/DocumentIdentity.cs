using System;
using System.Linq;
using OrqelithCommon.Exceptions;

namespace OrqelithClientes.Modules.Personas.Mapper;

public static class DocumentIdentity
{
    // A separate, SQL-computed comparison key protects uniqueness without rewriting the original identifier.
    public const string KeyProperty = "DocumentoNormalizado";
    public const string KeyColumn = "DOCUMENTO_NORMALIZADO";
    public const string KeyIndex = "IX_Persona_ORG_DOCUMENTO_NORMALIZADO";
    public const string KeyConstraint = "CK_Persona_DOCUMENTO_NORMALIZADO";
    public const string ComputedSql = "CONVERT(nvarchar(30), CASE WHEN UPPER([TIPO_DOCUMENTO] COLLATE Latin1_General_100_BIN2) IN (N'CC', N'CE', N'PPT', N'DNI', N'CURP', N'NIT') THEN UPPER(REPLACE(REPLACE(REPLACE([NUMERO_DOCUMENTO] COLLATE Latin1_General_100_BIN2, N' ', N''), N'.', N''), N'-', N'')) ELSE [NUMERO_DOCUMENTO] END) COLLATE DATABASE_DEFAULT";
    public const string ValidKeySql = "NOT (UPPER([TIPO_DOCUMENTO] COLLATE Latin1_General_100_BIN2) IN (N'CC', N'CE', N'PPT', N'DNI', N'CURP', N'NIT')) OR (LEN([DOCUMENTO_NORMALIZADO]) BETWEEN 1 AND 30 AND [DOCUMENTO_NORMALIZADO] COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^A-Z0-9]%')";

    public static string NormalizeType(string value) => value.Trim().ToUpperInvariant();
    public static string NormalizeNumber(string value) => value.Trim();

    // Keep zeros and all digits, including any suffix. The NIT verification digit is a separate field.
    // Unknown types and passport/OTRO are opaque; their existing equality semantics are preserved.
    public static bool UsesFormattingEquivalence(string type) => NormalizeType(type) is
        "CC" or "CE" or "PPT" or "DNI" or "CURP" or "NIT";

    public static string ComparisonKey(string type, string number)
    {
        var original = NormalizeNumber(number);
        if (original.Length is < 1 or > 30)
            throw new BusinessException("El número de documento debe contener entre 1 y 30 caracteres.");
        if (!UsesFormattingEquivalence(type))
            return original;
        // Accept only ASCII letters and digits or the explicit formatting separators.
        if (original.Any(c => !(c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or ' ' or '.' or '-')))
            throw new BusinessException("El número de documento contiene caracteres no permitidos para este tipo.");
        var key = original.ToUpperInvariant().Replace(" ", "").Replace(".", "").Replace("-", "");
        if (key.Length == 0)
            throw new BusinessException("El número de documento no puede contener solo separadores.");
        return key;
    }
}
