using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithCobros.Modules.Pagos.Dto;
using OrqelithCobros.Modules.Pagos.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Dto;
using OrqelithCommon.Security;

namespace OrqelithCobros.Modules.Pagos.Controllers;

[ApiController]
[Route("api/cobros/{cobroId:guid}")]
[Authorize]
public sealed class PagosController : ControllerBase
{
    private readonly IPagoService _service;
    public PagosController(IPagoService service) => _service = service;

    [HttpPost("pagos")]
    [OrqelithCommon.Realtime.NotifyTenantChange("pago", "created", "cobroId")]
    [Authorize(Policy = Permissions.PagosTotal)]
    public async Task<ActionResult<ApiResponseDto<PagoResponseDto>>> RegistrarPagoTotal(
        Guid cobroId, [FromBody] RegistrarPagoDto dto, [FromHeader(Name = "Idempotency-Key")] string? clave)
    {
        var result = await _service.RegistrarPagoTotalAsync(cobroId, dto, User.RequiredUserId(),
            clave ?? string.Empty, (User.IsInRole(Roles.AdministradorEmpresa) || User.IsInRole(Roles.AdministradorGlobal)));
        return Ok(ApiResponseDto<PagoResponseDto>.Ok(result, "Pago total registrado"));
    }

    [HttpPost("abonos")]
    [OrqelithCommon.Realtime.NotifyTenantChange("pago", "created", "cobroId")]
    [Authorize(Policy = Permissions.PagosAbono)]
    public async Task<ActionResult<ApiResponseDto<PagoResponseDto>>> RegistrarAbono(
        Guid cobroId, [FromBody] RegistrarPagoDto dto, [FromHeader(Name = "Idempotency-Key")] string? clave)
    {
        var result = await _service.RegistrarAbonoAsync(cobroId, dto, User.RequiredUserId(),
            clave ?? string.Empty, (User.IsInRole(Roles.AdministradorEmpresa) || User.IsInRole(Roles.AdministradorGlobal)));
        return Ok(ApiResponseDto<PagoResponseDto>.Ok(result, "Abono registrado"));
    }

    [HttpGet("saldo")]
    [Authorize(Policy = Permissions.PagosRead)]
    public async Task<ActionResult<ApiResponseDto<SaldoCobroResponseDto>>> Saldo(Guid cobroId, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<SaldoCobroResponseDto>.Ok(await _service.ObtenerSaldoAsync(cobroId,
            User.RequiredUserId(), (User.IsInRole(Roles.AdministradorEmpresa) || User.IsInRole(Roles.AdministradorGlobal)), cancellationToken)));

    [HttpPost("movimientos")]
    [Authorize(Policy = Permissions.PagosRead)]
    public async Task<ActionResult<ApiResponseDto<HistorialPagosResponseDto>>> Movimientos(
        Guid cobroId, [FromBody] MovimientosListRequestDto request, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<HistorialPagosResponseDto>.Ok(await _service.ObtenerHistorialAsync(cobroId,
            User.RequiredUserId(), request, (User.IsInRole(Roles.AdministradorEmpresa) || User.IsInRole(Roles.AdministradorGlobal)), cancellationToken)));
}
