using System;
using OrqelithCommon.Exceptions;

namespace OrqelithCommon.Contracts;

public static class ConcurrencyVersion
{
    public const string ConflictMessage = "El registro cambió después de consultarlo. Actualice la información antes de guardar nuevamente.";

    public static void RequireMatch(byte[]? expected, byte[] current)
    {
        if (expected is null || expected.Length != 8)
            throw new BusinessException("La versión del registro debe contener ocho bytes.");
        if (!expected.AsSpan().SequenceEqual(current))
            throw new ConflictException(ConflictMessage);
    }

    // Un null explícito representa una fila que todavía no existía al consultar.
    public static void RequireOptionalMatch(byte[]? expected, byte[]? current)
    {
        if (expected is not null && expected.Length != 8)
            throw new BusinessException("La versión del detalle debe contener ocho bytes.");
        if (expected is null && current is null)
            return;
        if (expected is null || current is null)
            throw new ConflictException(ConflictMessage);
        RequireMatch(expected, current);
    }
}
