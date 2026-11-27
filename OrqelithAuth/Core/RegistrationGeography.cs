using System;
using System.Collections.Generic;
using System.Text.Json;
using OrqelithCommon.Exceptions;
namespace OrqelithAuth.Core;

public static class RegistrationGeography
{
    private static readonly Lazy<Dictionary<string, Dictionary<string, string[]>>> Catalog = new(() =>
    {
        using var stream = typeof(RegistrationGeography).Assembly.GetManifestResourceStream("Orqelith.Geography.json")
            ?? throw new InvalidOperationException("Importe el catálogo geográfico antes de compilar.");
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string[]>>>(stream)
            ?? throw new InvalidOperationException("Catálogo geográfico inválido.");
    });
    public static IReadOnlyDictionary<string, string[]> Get(string country) => Catalog.Value.TryGetValue(country, out var regions) ? regions : new Dictionary<string, string[]>();
    public static void Validate(string? country, string? region, string? city)
    {
        if (string.IsNullOrWhiteSpace(region) && string.IsNullOrWhiteSpace(city))
            return;
        if (country is null || !RegistrationCatalogs.IsCountry(country) || !Get(country).TryGetValue(region ?? "", out var cities) ||
            (!string.IsNullOrWhiteSpace(city) && !Array.Exists(cities, c => string.Equals(c, city, StringComparison.Ordinal))))
            throw new BusinessException("Selecciona una combinación válida de país, departamento y ciudad.");
    }
}
