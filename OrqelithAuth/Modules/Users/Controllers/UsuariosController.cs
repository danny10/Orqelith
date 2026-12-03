using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Services;
using OrqelithCommon.Dto;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Users.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize]
public sealed class UsuariosController : ControllerBase
{
    private readonly IUsuarioService _service;
    public UsuariosController(IUsuarioService service) => _service = service;

    [HttpGet("me")]
    public async Task<ActionResult<ApiResponseDto<UsuarioDto>>> GetMe(CancellationToken ct = default) =>
        Ok(ApiResponseDto<UsuarioDto>.Ok(await _service.GetByIdAsync(User.RequiredUserId(), ct)));
}
