using System.Collections.Generic;

namespace OrqelithAuth.Modules.Geography.Services;

public interface IGeographyService
{
    IReadOnlyDictionary<string, string[]>? Get(string country);
}
