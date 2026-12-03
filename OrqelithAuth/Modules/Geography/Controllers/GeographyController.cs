using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Geography.Services;
namespace OrqelithAuth.Modules.Users;

[ApiController, Authorize, Route("api/catalogos/geografia")]
public sealed class GeographyController(IGeographyService service) : ControllerBase
{
    [HttpGet("{pais}")]
    [ProducesResponseType(typeof(IReadOnlyDictionary<string, string[]>), 200)]
    public IActionResult Get(string pais)
    {
        var result = service.Get(pais);
        return result is null ? BadRequest() : Ok(result);
    }
}
