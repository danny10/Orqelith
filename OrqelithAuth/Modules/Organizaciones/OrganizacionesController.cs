using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Auditoria.Dto;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Dto;
namespace OrqelithAuth.Modules.Organizaciones.Controllers;
public sealed record CrearOrganizacionDto([param: Required, MaxLength(180)] string Nombre);
public sealed record AsignarMembresiaDto([param: Required, EmailAddress] string Email,
    [param: Required] string Rol, string[]? Permisos);
public sealed record OrganizacionItem(Guid Id, string Nombre, bool Activa);
[ApiController]
[Route("api/organizaciones")]
[Authorize]
public sealed class OrganizacionesController : ControllerBase
{
    private readonly AuthDbContext _db;
    private readonly UserManager<Usuario> _users;
    public OrganizacionesController(AuthDbContext db, UserManager<Usuario> users)
    { _db = db; _users = users; }
    [HttpPost("mias")]
    public async Task<IActionResult> Mias([FromBody] MisOrganizacionesListRequestDto request)
    {
        var (campo, asc) = ListRules.Validate(request, "nombre", "nombre", "rol");
        var nombre = ListRules.Text(request.Nombre, 180);
        var rol = ListRules.Text(request.Rol, 40);
        var userId = User.RequiredUserId();
        var query = _db.Membresias.AsNoTracking().Where(m =>
            m.UsuarioId == userId && m.Activa && m.Organizacion.Activa);
        if (nombre is not null) query = query.Where(m => m.Organizacion.Nombre.Contains(nombre));
        if (rol is not null) query = query.Where(m => m.Rol == rol);
        var total = await query.CountAsync();
        var ordered = campo == "rol"
            ? (asc ? query.OrderBy(m => m.Rol) : query.OrderByDescending(m => m.Rol))
            : (asc ? query.OrderBy(m => m.Organizacion.Nombre) : query.OrderByDescending(m => m.Organizacion.Nombre));
        var items = await ordered.ThenBy(m => m.OrganizacionId)
            .Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina)
            .Select(m => new { m.OrganizacionId, m.Organizacion.Nombre, m.Rol, m.Permisos })
            .ToListAsync();
        return Ok(new { pagina = request.Pagina, tamanoPagina = request.TamanoPagina,
            totalRegistros = total, totalPaginas = total == 0 ? 0 : (total - 1) / request.TamanoPagina + 1,
            registros = items });
    }
    [HttpPost("listar")]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    public async Task<IActionResult> Todas([FromBody] OrganizacionesListRequestDto request)
    {
        var (campo, asc) = ListRules.Validate(request, "nombre", "nombre", "creadaUtc", "activa");
        var nombre = ListRules.Text(request.Nombre, 180);
        var query = _db.Organizaciones.AsNoTracking().AsQueryable();
        if (nombre is not null) query = query.Where(o => o.Nombre.Contains(nombre));
        if (request.Activa.HasValue) query = query.Where(o => o.Activa == request.Activa.Value);
        var total = await query.CountAsync();
        var ordered = campo switch
        {
            "creadautc" => asc ? query.OrderBy(o => o.CreadaUtc) : query.OrderByDescending(o => o.CreadaUtc),
            "activa" => asc ? query.OrderBy(o => o.Activa) : query.OrderByDescending(o => o.Activa),
            _ => asc ? query.OrderBy(o => o.Nombre) : query.OrderByDescending(o => o.Nombre)
        };
        var items = await ordered.ThenBy(o => o.Id)
            .Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina)
            .Select(o => new OrganizacionItem(o.Id, o.Nombre, o.Activa)).ToListAsync();
        return Ok(PagedResponseDto<OrganizacionItem>.Create(request.Pagina, request.TamanoPagina, total, items));
    }
    [HttpPost]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    public async Task<IActionResult> Crear(CrearOrganizacionDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nombre)) throw new BusinessException("Nombre obligatorio.");
        var entity = new Organizacion { Nombre = dto.Nombre.Trim() };
        _db.Organizaciones.Add(entity);
        _db.EventosAuditoria.Add(new AuditEvent { ActorId = User.RequiredUserId(), OrganizacionId = entity.Id,
            Accion = "ORGANIZACION_CREADA", Referencia = entity.Id.ToString() });
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Todas), new { id = entity.Id }, new { entity.Id, entity.Nombre });
    }
    [HttpPut("{orgId:guid}/miembros")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    public async Task<IActionResult> Asignar(Guid orgId, AsignarMembresiaDto dto)
    {
        if (orgId == Guid.Empty || !await _db.Organizaciones.AnyAsync(o => o.Id == orgId && o.Activa))
            throw new NotFoundException("Organización no encontrada.");
        bool global = User.IsInRole(global::OrqelithCommon.Constants.Roles.AdministradorGlobal);
        bool enterprise = User.IsInRole(global::OrqelithCommon.Constants.Roles.AdministradorEmpresa) &&
            Guid.TryParse(User.FindFirst("org_id")?.Value, out var loggedOrg) && loggedOrg == orgId;
        if (!global && !enterprise) throw new UnauthorizedAppException("Sin permiso para esta organización.");
        if (dto.Rol != global::OrqelithCommon.Constants.Roles.Operador && dto.Rol != global::OrqelithCommon.Constants.Roles.AdministradorEmpresa)
            throw new BusinessException("Rol no permitido.");
        if (dto.Rol == global::OrqelithCommon.Constants.Roles.AdministradorEmpresa && !global)
            throw new UnauthorizedAppException("Solo el Administrador Global puede designar administradores de empresa.");
        var allowed = Permissions.OperatorAllowlist;
        var requested = dto.Permisos ?? Array.Empty<string>();
        if (dto.Rol == global::OrqelithCommon.Constants.Roles.Operador && requested.Any(p => !allowed.Contains(p, StringComparer.Ordinal)))
            throw new BusinessException("Permiso de operador no autorizado.");
        if (dto.Rol != global::OrqelithCommon.Constants.Roles.Operador && requested.Length > 0)
            throw new BusinessException("Los permisos del administrador de empresa se derivan de su rol.");
        var user = await _users.FindByEmailAsync(dto.Email.Trim())
            ?? throw new NotFoundException("El usuario debe registrarse antes de recibir membresía.");
        if (!user.Activo || !user.EmailConfirmed)
            throw new BusinessException("El usuario debe estar activo y confirmar su correo antes de ingresar a una organización.");
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var membership = await _db.Membresias.SingleOrDefaultAsync(m => m.OrganizacionId == orgId && m.UsuarioId == user.Id);
        var permissionString = string.Join(',', requested.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal));
        if (membership is null)
        {
            membership = new Membresia { OrganizacionId = orgId, UsuarioId = user.Id };
            _db.Membresias.Add(membership);
        }
        membership.Rol = dto.Rol;
        membership.Permisos = dto.Rol == global::OrqelithCommon.Constants.Roles.Operador ? permissionString : string.Empty;
        membership.Activa = true;
        _db.EventosAuditoria.Add(new AuditEvent { ActorId = User.RequiredUserId(), OrganizacionId = orgId,
            Accion = "MEMBRESIA_ACTUALIZADA", Referencia = user.Id.ToString() });
        await _db.SaveChangesAsync();
        // Revocación inmediata: los tokens antiguos dejan de tener rol/permisos vigentes.
        await _db.RefreshTokens.Where(t => t.UsuarioId == user.Id && t.RevocadoUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevocadoUtc, (DateTimeOffset?)DateTimeOffset.UtcNow));
        await transaction.CommitAsync();
        return NoContent();
    }
    [HttpPost("{orgId:guid}/auditoria")]
    [Authorize(Policy = Permissions.AuditoriaRead)]
    public async Task<IActionResult> Auditoria(Guid orgId, [FromBody] AuditoriaListRequestDto request)
    {
        if (!User.IsInRole(global::OrqelithCommon.Constants.Roles.AdministradorGlobal) &&
            !(User.IsInRole(global::OrqelithCommon.Constants.Roles.AdministradorEmpresa) &&
              Guid.TryParse(User.FindFirst("org_id")?.Value, out var selected) && selected == orgId))
            throw new UnauthorizedAppException("Sin permiso para esta organización.");
        var (campo, asc) = ListRules.Validate(request, "creadautc", "creadaUtc", "accion");
        ListRules.Dates(request.DesdeUtc, request.HastaUtc);
        var accion = ListRules.Text(request.Accion, 90);
        var query = _db.EventosAuditoria.AsNoTracking().Where(a =>
            a.OrganizacionId == orgId &&
            (!request.ActorId.HasValue || a.ActorId == request.ActorId.Value) &&
            (!request.DesdeUtc.HasValue || a.CreadaUtc >= request.DesdeUtc.Value) &&
            (!request.HastaUtc.HasValue || a.CreadaUtc <= request.HastaUtc.Value));
        if (accion is not null) query = query.Where(a => a.Accion.Contains(accion));
        var total = await query.CountAsync();
        var ordered = campo == "accion"
            ? (asc ? query.OrderBy(a => a.Accion) : query.OrderByDescending(a => a.Accion))
            : (asc ? query.OrderBy(a => a.CreadaUtc) : query.OrderByDescending(a => a.CreadaUtc));
        var registros = await (asc ? ordered.ThenBy(a => a.Id) : ordered.ThenByDescending(a => a.Id))
            .Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina).ToListAsync();
        return Ok(PagedResponseDto<AuditEvent>.Create(request.Pagina, request.TamanoPagina, total, registros));
    }
}
