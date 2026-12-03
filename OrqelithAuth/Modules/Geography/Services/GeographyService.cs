using System.Collections.Generic;
using OrqelithAuth.Core;
namespace OrqelithAuth.Modules.Geography.Services;

public sealed class GeographyService : IGeographyService
{
    public IReadOnlyDictionary<string, string[]>? Get(string country) => RegistrationCatalogs.IsCountry(country) ? RegistrationGeography.Get(country) : null;
}
