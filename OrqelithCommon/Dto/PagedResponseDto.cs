using System;
using System.Collections.Generic;
using OrqelithCommon.Exceptions;
namespace OrqelithCommon.Dto;

/// <summary>Contrato común de listados; el filtrado del tenant precede a Count/Skip/Take.</summary>
public sealed record PagedResponseDto<T>(int Pagina, int TamanoPagina, int TotalRegistros,
    int TotalPaginas, IReadOnlyList<T> Registros)
{
    public static PagedResponseDto<T> Create(int pagina, int tamanoPagina, int total, IReadOnlyList<T> items) =>
        new(pagina, tamanoPagina, total, total == 0 ? 0 : (total - 1) / tamanoPagina + 1, items);
}
public static class PageBounds
{
    public const int DefaultSize = 20;
    public const int MaximumSize = 100;
    public static void Validate(int pagina, int tamanoPagina)
    {
        if (pagina < 1 || tamanoPagina < 1 || tamanoPagina > MaximumSize ||
            (long)(pagina - 1) * tamanoPagina > int.MaxValue)
            throw new BusinessException("Página inválida; tamanoPagina debe estar entre 1 y 100.");
    }
}
