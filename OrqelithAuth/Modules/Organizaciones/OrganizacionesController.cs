using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Services;
using System.Threading;
using OrqelithAuth.Modules.Auditoria.Dto;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Dto;
namespace OrqelithAuth.Modules.Organizaciones.Controllers;

public sealed record AsignarMembresiaDto([param: Required, EmailAddress] string Email,
    [param: Required] string Rol, string[]? Permisos);
[ApiController]
[Route("api/organizaciones")]
[Authorize]
public sealed class OrganizacionesController : ControllerBase
{
    private readonly AuthDbContext _db;
    private readonly OrganizacionesService _service;
    public OrganizacionesController(AuthDbContext db, OrganizacionesService service)
    {
        _db = db;
        _service = service;
    }
    [HttpPost("mias")]
    public async Task<IActionResult> Mias([FromBody] MisOrganizacionesListRequestDto request)
    {
        var (campo, asc) = ListRules.Validate(request, "nombre", "nombre", "rol");
        var nombre = ListRules.Text(request.Nombre, 180);
        var rol = ListRules.Text(request.Rol, 40);
        var userId = User.RequiredUserId();
        var query = _db.Membresias.AsNoTracking().Where(m =>
            m.UsuarioId == userId && m.Activa && m.Organizacion.Activa);
        if (nombre is not null)
            query = query.Where(m => m.Organizacion.Nombre.Contains(nombre));
        if (rol is not null)
            query = query.Where(m => m.Rol == rol);
        var total = await query.CountAsync();
        var ordered = campo == "rol"
            ? (asc ? query.OrderBy(m => m.Rol) : query.OrderByDescending(m => m.Rol))
            : (asc ? query.OrderBy(m => m.Organizacion.Nombre) : query.OrderByDescending(m => m.Organizacion.Nombre));
        var items = await ordered.ThenBy(m => m.OrganizacionId)
            .Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina)
            .Select(m => new
            {
                m.OrganizacionId,
                m.Organizacion.Nombre,
                m.Rol,
                m.Permisos
            })
            .ToListAsync();
        return Ok(new
        {
            pagina = request.Pagina,
            tamanoPagina = request.TamanoPagina,
            totalRegistros = total,
            totalPaginas = total == 0 ? 0 : (total - 1) / request.TamanoPagina + 1,
            registros = items
        });
    }
    [HttpPost("listar")]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    public async Task<IActionResult> Todas([FromBody] OrganizacionesListRequestDto request, CancellationToken ct) =>
        Ok(await _service.List(request, User, ct));

    [HttpPost]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    public async Task<IActionResult> Crear(AltaOrganizacionDto dto, CancellationToken ct) =>
        StatusCode(201, await _service.Create(dto, User, HttpContext.TraceIdentifier, ct));

    [HttpGet("{orgId:guid}")]
    public async Task<IActionResult> Detail(Guid orgId, CancellationToken ct) => Ok(await _service.Detail(orgId, User, ct));

    [HttpGet("actual")]
    public async Task<IActionResult> Actual(CancellationToken ct) =>
        Guid.TryParse(User.FindFirst("org_id")?.Value, out var org) ? Ok(await _service.Detail(org, User, ct)) : BadRequest(new
        {
            detail = "Selecciona una organización."
        });

    [HttpPut("{orgId:guid}")]
    public async Task<IActionResult> Update(Guid orgId, ActualizarOrganizacionDto dto, CancellationToken ct) =>
        Ok(await _service.Update(orgId, dto, User, HttpContext.TraceIdentifier, ct));

    [HttpPatch("{orgId:guid}/estado")]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    public async Task<IActionResult> State(Guid orgId, EstadoOrganizacionDto dto, CancellationToken ct) =>
        Ok(await _service.State(orgId, dto, User, HttpContext.TraceIdentifier, ct));

    [HttpPost("estado/impacto")]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    public async Task<IActionResult> StateImpact(LoteOrganizacionesDto dto, CancellationToken ct) => Ok(await _service.PreviewState(dto, User, ct));

    [HttpPost("estado/lote")]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    public async Task<IActionResult> StateBatch(LoteOrganizacionesDto dto, CancellationToken ct) => Ok(await _service.BatchState(dto, User, HttpContext.TraceIdentifier, ct));

    [HttpPost("{orgId:guid}/usuarios/listar")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    public async Task<IActionResult> Members(Guid orgId, MiembrosListRequestDto dto, CancellationToken ct) =>
        Ok(await _service.Members(orgId, dto, User, ct));

    [HttpPost("{orgId:guid}/usuarios")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    public async Task<IActionResult> AddMember(Guid orgId, AltaMiembroDto dto, CancellationToken ct) =>
        StatusCode(201, await _service.AddMember(orgId, dto, User, HttpContext.TraceIdentifier, ct));

    [HttpPut("{orgId:guid}/usuarios/{usuarioId:guid}")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    public async Task<IActionResult> ChangeMember(Guid orgId, Guid usuarioId, CambiarMiembroDto dto, CancellationToken ct)
    {
        await _service.ChangeMember(orgId, usuarioId, dto, User, HttpContext.TraceIdentifier, ct);
        return NoContent();
    }

    [HttpPost("{orgId:guid}/usuarios/{usuarioId:guid}/invitacion")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth-public")]
    public async Task<IActionResult> Resend(Guid orgId, Guid usuarioId, CancellationToken ct) =>
        Ok(await _service.ResendInvite(orgId, usuarioId, User, HttpContext.TraceIdentifier, ct));

    // Compatibilidad de ruta: la asignación antigua no puede eludir las reglas del nuevo servicio.
    [HttpPut("{orgId:guid}/miembros")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    public async Task<IActionResult> Asignar(Guid orgId, AsignarMembresiaDto dto, CancellationToken ct)
    {
        await _service.AssignExisting(orgId, dto.Email, dto.Rol, dto.Permisos, User, HttpContext.TraceIdentifier, ct);
        return NoContent();
    }
    [HttpPost("{orgId:guid}/auditoria")]
    [Authorize(Policy = Permissions.AuditoriaRead, Roles = global::OrqelithCommon.Constants.Roles.AdministradorGlobal)]
    public async Task<IActionResult> Auditoria(Guid orgId, [FromBody] AuditoriaListRequestDto request, CancellationToken ct)
    {
        await _service.AuthorizeAudit(orgId, User, ct);
        return await AuditList(orgId, request, ct);
    }
    [HttpPost("auditoria/listar")]
    [Authorize(Policy = Permissions.AuditoriaRead, Roles = global::OrqelithCommon.Constants.Roles.AdministradorGlobal)]
    public Task<IActionResult> AuditoriaGlobal([FromBody] AuditoriaListRequestDto request, CancellationToken ct) => AuditList(null, request, ct);

    private async Task<IActionResult> AuditList(Guid? orgId, AuditoriaListRequestDto request, CancellationToken ct)
    {
        var (campo, asc) = ListRules.Validate(request, "creadautc", "creadaUtc", "accion");
        ListRules.Dates(request.DesdeUtc, request.HastaUtc);
        var accion = ListRules.Text(request.Accion, 90);
        var entidad = ListRules.Text(request.Entidad, 60);
        var query = _db.EventosAuditoria.AsNoTracking().Where(a =>
            (!orgId.HasValue || a.OrganizacionId == orgId.Value) &&
            (!request.ActorId.HasValue || a.ActorId == request.ActorId.Value) &&
            (!request.DesdeUtc.HasValue || a.CreadaUtc >= request.DesdeUtc.Value) &&
            (!request.HastaUtc.HasValue || a.CreadaUtc <= request.HastaUtc.Value));
        var actorName = ListRules.Text(request.ActorNombre, 180);
        if (actorName != null)
            query = query.Where(a => _db.Users.Any(u => u.Id == a.ActorId && (u.NombreCompleto.Contains(actorName) || (u.Email != null && u.Email.Contains(actorName)))));
        if (accion is not null)
            query = query.Where(a => a.Accion.Contains(accion));
        if (entidad is not null)
            query = query.Where(a => a.Entidad == entidad);
        var total = await query.CountAsync(ct);
        var ordered = campo == "accion"
            ? (asc ? query.OrderBy(a => a.Accion) : query.OrderByDescending(a => a.Accion))
            : (asc ? query.OrderBy(a => a.CreadaUtc) : query.OrderByDescending(a => a.CreadaUtc));
        var registros = await (asc ? ordered.ThenBy(a => a.Id) : ordered.ThenByDescending(a => a.Id))
            .Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina)
            .Select(a => new
            {
                a.Id,
                a.ActorId,
                a.OrganizacionId,
                a.Accion,
                a.Referencia,
                a.CreadaUtc,
                a.Entidad,
                a.EntidadId,
                a.ValoresAnteriores,
                a.ValoresNuevos,
                a.CamposModificados,
                a.Motivo,
                a.TransactionId,
                ActorNombre = _db.Users.Where(u => u.Id == a.ActorId).Select(u => u.NombreCompleto).FirstOrDefault(),
                OrganizacionNombre = _db.Organizaciones.Where(o => o.Id == a.OrganizacionId).Select(o => o.Nombre).FirstOrDefault(),
                EntidadNombre = a.Entidad == "Usuario" || a.Entidad == "Membresia" || a.Entidad == "CuentaPersonal" ? _db.Users.Where(u => u.Id.ToString() == a.EntidadId).Select(u => u.NombreCompleto).FirstOrDefault() :
                    a.Entidad == "Organizacion" ? _db.Organizaciones.Where(o => o.Id == a.OrganizacionId).Select(o => o.Nombre).FirstOrDefault() :
                    a.Entidad == "UnidadOrganizacional" ? _db.UnidadesOrganizacionales.Where(u => u.OrganizacionId == a.OrganizacionId && u.Id.ToString() == a.EntidadId).Select(u => u.Nombre).FirstOrDefault() :
                    a.Entidad == "SolicitudFlujo" ? _db.SolicitudesFlujo.Where(u => u.OrganizacionId == a.OrganizacionId && u.Id.ToString() == a.EntidadId).Select(u => u.Titulo).FirstOrDefault() :
                    a.Entidad == "ReglaFlujo" ? _db.ReglasFlujo.Where(u => u.OrganizacionId == a.OrganizacionId && u.Codigo == a.EntidadId).Select(u => u.Nombre).FirstOrDefault() :
                    a.Entidad == "OrganizacionModulo" || a.Entidad == "AsignacionSucursal" ? a.Referencia : null
            }).ToListAsync(ct);
        return Ok(new
        {
            pagina = request.Pagina,
            tamanoPagina = request.TamanoPagina,
            totalRegistros = total,
            totalPaginas = total == 0 ? 0 : (total - 1) / request.TamanoPagina + 1,
            registros
        });
    }
}
