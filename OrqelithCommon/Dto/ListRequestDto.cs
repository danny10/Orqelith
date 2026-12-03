using System;
using System.Linq;
using OrqelithCommon.Exceptions;

namespace OrqelithCommon.Dto;

/// <summary>Only search/pagination/sort criteria; never accepts a tenant identifier.</summary>
public class ListRequestDto
{
    public int Pagina { get; set; } = 1;
    public int TamanoPagina { get; set; } = PageBounds.DefaultSize;
    public string? OrdenCampo
    {
        get; set;
    }
    public string OrdenDireccion { get; set; } = "desc";
}

public static class ListRules
{
    public static (string Campo, bool Ascendente) Validate(ListRequestDto request,
        string campoDefecto, params string[] camposPermitidos)
    {
        if (request is null)
            throw new BusinessException("Se requiere el cuerpo de búsqueda.");
        PageBounds.Validate(request.Pagina, request.TamanoPagina);
        return ValidateSort(request, campoDefecto, camposPermitidos);
    }

    public static (string Campo, bool Ascendente) ValidateSort(ListRequestDto request,
        string campoDefecto, params string[] camposPermitidos)
    {
        if (request is null)
            throw new BusinessException("Se requiere la búsqueda.");
        var field = string.IsNullOrWhiteSpace(request.OrdenCampo) ? campoDefecto : request.OrdenCampo.Trim();
        if (!camposPermitidos.Contains(field, StringComparer.OrdinalIgnoreCase))
            throw new BusinessException("Campo de ordenamiento no permitido.");
        var direction = request.OrdenDireccion?.Trim() ?? "desc";
        if (!direction.Equals("asc", StringComparison.OrdinalIgnoreCase) &&
            !direction.Equals("desc", StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("La dirección debe ser asc o desc.");
        return (field.ToLowerInvariant(), direction.Equals("asc", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Limits input cost; EF Core parameterizes all search values.</summary>
    public static string? Text(string? value, int max = 120)
    {
        if (value is null)
            return null;
        var normalized = value.Trim();
        if (normalized.Length > max)
            throw new BusinessException($"Un filtro de búsqueda supera el máximo de {max} caracteres.");
        return normalized.Length == 0 ? null : normalized;
    }
    public static void Dates(DateTimeOffset? from, DateTimeOffset? to)
    {
        if (from > to)
            throw new BusinessException("El rango de fechas es inválido.");
    }
    public static void Amounts(decimal? from, decimal? to)
    {
        if ((from.HasValue && from.Value < 0) || (to.HasValue && to.Value < 0) || from > to)
            throw new BusinessException("El rango de montos es inválido.");
    }
}
