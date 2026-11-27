using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Core;
namespace OrqelithAuth.Modules.Users;

[ApiController, Authorize, Route("api/catalogos/geografia")]
public sealed class GeographyController : ControllerBase
{
    [HttpGet("{pais}")]
    public IActionResult Get(string pais) => RegistrationCatalogs.IsCountry(pais) ? Ok(RegistrationGeography.Get(pais)) : BadRequest();
}
