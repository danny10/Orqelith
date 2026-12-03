using System;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Contracts;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Storage;
using OrqelithAuth.Modules.Personal.Dto;
using CompanyRoles = OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.GestionUsuarios.Repository;

public sealed class GestionUsuariosRepository(AuthDbContext db, TimeProvider? clock = null)
{
    internal Task<IDbContextTransaction> BeginAsync(CancellationToken ct) => db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
    internal Task<int> SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
    internal void AddAudit(AuditEvent audit) => db.EventosAuditoria.Add(audit);
    internal Task<int> RevokeAsync(Guid user, CancellationToken ct) => RevokeBatchAsync(new[] { user }, ct);

    public async Task<PagedResponseDto<GestionUsuarioItem>> UserList(GestionUsuariosListDto request, Guid? scope, Guid actorId, CancellationToken ct, bool paginated = true)
    {
        if (scope.HasValue && request.OrganizacionId.HasValue && scope != request.OrganizacionId)
            throw new ForbiddenAppException("Organización no autorizada.");
        var org = scope ?? request.OrganizacionId;
        // Shared identity is editable only if the administrator controls every membership, including inactive ones.
        var editableIds = db.Users.Where(u => !db.Membresias.Any(m => m.UsuarioId == u.Id && (m.Rol != CompanyRoles.Operador || !db.Membresias.Any(a => a.UsuarioId == actorId && a.OrganizacionId == m.OrganizacionId && a.Activa && a.Organizacion.Activa && a.Rol == CompanyRoles.AdministradorEmpresa)))).Select(u => u.Id);
        if (paginated)
            PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var (sort, asc) = ListRules.ValidateSort(request, "nombre", "nombre", "email", "rol", "organizacion", "activa", "usuarioactivo");
        var search = ListRules.Text(request.Busqueda, 256);
        var role = ListRules.Text(request.Rol, 40);
        var query = db.Membresias.AsNoTracking().Where(m => !org.HasValue || m.OrganizacionId == org.Value);
        if (request.UsuarioId.HasValue)
            query = query.Where(m => m.UsuarioId == request.UsuarioId.Value);
        if (search != null)
            query = query.Where(m => m.Usuario.NombreCompleto.Contains(search) || (m.Usuario.Email != null && m.Usuario.Email.Contains(search)) || ((!scope.HasValue || editableIds.Contains(m.UsuarioId)) && m.Usuario.NumeroDocumento != null && m.Usuario.NumeroDocumento.Contains(search)));
        if (role != null)
            query = query.Where(m => m.Rol == role);
        if (request.Activa.HasValue)
            query = query.Where(m => (m.Activa && m.Organizacion.Activa) == request.Activa.Value);
        if (request.UsuarioActivo.HasValue)
            query = query.Where(m => m.Usuario.Activo == request.UsuarioActivo.Value);
        var grouped = request.AgruparUsuarios && !scope.HasValue && !org.HasValue;
        var matched = query;
        // One matching membership per user BEFORE pagination. All other memberships are loaded only for this page.
        if (grouped)
            query = matched.Where(m => m.OrganizacionId == matched.Where(x => x.UsuarioId == m.UsuarioId).OrderByDescending(x => db.EventosAuditoria.Any(e => e.Accion == "USUARIO_CREADO" && e.EntidadId == x.UsuarioId.ToString() && e.OrganizacionId == x.OrganizacionId)).ThenBy(x => x.Organizacion.Nombre).ThenBy(x => x.OrganizacionId).Select(x => x.OrganizacionId).First());
        var total = paginated ? await query.CountAsync(ct) : 0;
        var ordered = sort switch
        {
            "email" => asc ? query.OrderBy(m => m.Usuario.Email) : query.OrderByDescending(m => m.Usuario.Email),
            "rol" => asc ? query.OrderBy(m => m.Rol) : query.OrderByDescending(m => m.Rol),
            "organizacion" => asc ? query.OrderBy(m => m.Organizacion.Nombre) : query.OrderByDescending(m => m.Organizacion.Nombre),
            "activa" => asc ? query.OrderBy(m => m.Activa && m.Organizacion.Activa) : query.OrderByDescending(m => m.Activa && m.Organizacion.Activa),
            "usuarioactivo" => asc ? query.OrderBy(m => m.Usuario.Activo) : query.OrderByDescending(m => m.Usuario.Activo),
            _ => asc ? query.OrderBy(m => m.Usuario.NombreCompleto) : query.OrderByDescending(m => m.Usuario.NombreCompleto)
        };
        IQueryable<GestionUsuarioItem> Project(IQueryable<Membresia> q) => q.Select(m => new GestionUsuarioItem(m.UsuarioId, m.OrganizacionId, m.Organizacion.Nombre, m.Usuario.NombreCompleto, m.Usuario.Email, m.Rol, m.Permisos, m.Activa, m.Usuario.Activo, m.Usuario.EmailConfirmed, (!scope.HasValue || editableIds.Contains(m.UsuarioId)) ? m.Usuario.PhoneNumber : null, (!scope.HasValue || editableIds.Contains(m.UsuarioId)) ? m.Usuario.ConcurrencyStamp : null, (!scope.HasValue || editableIds.Contains(m.UsuarioId)) ? new DatosPersonalesDto
        {
            PrimerNombre = m.Usuario.PrimerNombre,
            SegundoNombre = m.Usuario.SegundoNombre,
            PrimerApellido = m.Usuario.PrimerApellido,
            SegundoApellido = m.Usuario.SegundoApellido,
            PaisDocumento = m.Usuario.PaisDocumento,
            TipoDocumento = m.Usuario.TipoDocumento,
            NumeroDocumento = m.Usuario.NumeroDocumento,
            Sexo = m.Usuario.Sexo,
            FechaNacimiento = m.Usuario.FechaNacimiento,
            PaisResidencia = m.Usuario.PaisResidencia,
            Departamento = m.Usuario.Departamento,
            Ciudad = m.Usuario.Ciudad,
            Direccion = m.Usuario.Direccion,
            Telefono = m.Usuario.PhoneNumber
        } : null, m.Usuario.ActivacionAdministrativa, m.Usuario.CambioContrasenaPendiente, m.Organizacion.Activa, null, null, m.Usuario.SuspendidoPorOrganizacion, m.RowVersion));
        var sorted = ordered.ThenBy(m => m.OrganizacionId).ThenBy(m => m.UsuarioId);
        var window = paginated ? sorted.Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina) : sorted.Take(PageBounds.MaximumSize);
        var items = await Project(window).ToListAsync(ct);
        if (grouped && items.Count > 0)
        {
            var ids = items.Select(m => m.UsuarioId).ToArray();
            var idStrings = ids.Select(id => id.ToString()).ToArray();
            var all = await Project(db.Membresias.AsNoTracking().Where(m => ids.Contains(m.UsuarioId))).ToListAsync(ct);
            // Origin is shown only when historical creation evidence actually exists, never guessed from GUIDs.
            var origins = await db.EventosAuditoria.AsNoTracking().Where(e => e.Accion == "USUARIO_CREADO" && e.EntidadId != null && idStrings.Contains(e.EntidadId) && e.OrganizacionId.HasValue).OrderBy(e => e.CreadaUtc).ThenBy(e => e.Id).Select(e => new
            {
                e.EntidadId,
                e.OrganizacionId
            }).ToListAsync(ct);
            var membershipsByUser = all.ToLookup(m => m.UsuarioId);
            var originsByUser = origins.ToLookup(e => e.EntidadId, StringComparer.Ordinal);
            items = items.Select(row =>
            {
                var memberships = membershipsByUser[row.UsuarioId].OrderBy(m => m.Organizacion).ThenBy(m => m.OrganizacionId).ToArray();
                var organizationIds = memberships.Select(m => (Guid?)m.OrganizacionId).ToHashSet();
                var origin = originsByUser[row.UsuarioId.ToString()].FirstOrDefault(e => organizationIds.Contains(e.OrganizacionId))?.OrganizacionId;
                return row with
                {
                    Membresias = memberships,
                    OrganizacionOrigenId = origin
                };
            }).ToList();
        }
        return PagedResponseDto<GestionUsuarioItem>.Create(paginated ? request.Pagina : 1, paginated ? request.TamanoPagina : PageBounds.MaximumSize, paginated ? total : items.Count, items);
    }

    public async Task<PagedResponseDto<DestinoItem>> Destinations(DestinosListDto request, Guid? scope, Guid actorId, CancellationToken ct, bool paginated = true)
    {
        if (paginated)
            PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var (sort, asc) = ListRules.ValidateSort(request, "nombre", "nombre");
        var text = ListRules.Text(request.Nombre, 180);
        var query = db.Organizaciones.AsNoTracking().Where(o => ((!request.SoloActivas && !scope.HasValue) || o.Activa) && (!request.Id.HasValue || o.Id == request.Id.Value));
        if (scope.HasValue)
            query = query.Where(o => db.Membresias.Any(m => m.UsuarioId == actorId && m.OrganizacionId == o.Id && m.Activa && m.Rol == CompanyRoles.AdministradorEmpresa));
        if (text != null)
            query = query.Where(o => o.Nombre.Contains(text));
        var total = paginated ? await query.CountAsync(ct) : 0;
        var ordered = (asc ? query.OrderBy(o => o.Nombre) : query.OrderByDescending(o => o.Nombre)).ThenBy(o => o.Id);
        var window = paginated ? ordered.Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina) : ordered.Take(PageBounds.MaximumSize);
        var items = await window.Select(o => new DestinoItem(o.Id, o.Nombre)).ToListAsync(ct);
        return PagedResponseDto<DestinoItem>.Create(paginated ? request.Pagina : 1, paginated ? request.TamanoPagina : PageBounds.MaximumSize, paginated ? total : items.Count, items);
    }
    internal Task<Membresia?> FindMemberAsync(Guid org, Guid user, CancellationToken ct) => db.Membresias.Include(m => m.Usuario).SingleOrDefaultAsync(m => m.OrganizacionId == org && m.UsuarioId == user, ct);
    internal Task<Organizacion?> FindDestinationAsync(Guid dest, CancellationToken ct) => db.Organizaciones.SingleOrDefaultAsync(o => o.Id == dest && o.Activa, ct);
    internal Task<bool> IsDestinationAdminAsync(Guid dest, Guid actor, CancellationToken ct) => db.Membresias.AnyAsync(m => m.OrganizacionId == dest && m.UsuarioId == actor && m.Activa && m.Rol == CompanyRoles.AdministradorEmpresa, ct);
    internal Task<List<Guid>> ExistingDestinationUsersAsync(Guid dest, Guid[] users, CancellationToken ct) =>
        db.Membresias.AsNoTracking().Where(m => m.OrganizacionId == dest && users.Contains(m.UsuarioId))
            .Select(m => m.UsuarioId).ToListAsync(ct);
    internal Task<List<Membresia>> FindMembersAsync(Guid org, Guid[] users, CancellationToken ct) =>
        db.Membresias.Include(m => m.Usuario).Where(m => m.OrganizacionId == org && users.Contains(m.UsuarioId)).ToListAsync(ct);
    internal Task<List<Guid>> GlobalUsersAsync(Guid[] users, string normalizedRole, CancellationToken ct) =>
        (from assignment in db.UserRoles
         join role in db.Roles on assignment.RoleId equals role.Id
         where users.Contains(assignment.UserId) && role.NormalizedName == normalizedRole
         select assignment.UserId).ToListAsync(ct);
    internal Task<int> RevokeBatchAsync(Guid[] users, CancellationToken ct)
    {
        var now = (clock ?? TimeProvider.System).GetUtcNow();
        return db.RefreshTokens.Where(r => users.Contains(r.UsuarioId) && r.RevocadoUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RevocadoUtc, (DateTimeOffset?)now), ct);
    }
    internal void AddMember(Membresia member) => db.Membresias.Add(member);
    internal Task<bool> OutsideAdministrationAsync(Guid id, Guid actorId, CancellationToken ct) => db.Membresias.AnyAsync(m => m.UsuarioId == id && (m.Rol != CompanyRoles.Operador || !db.Membresias.Any(a => a.UsuarioId == actorId && a.OrganizacionId == m.OrganizacionId && a.Activa && a.Organizacion.Activa && a.Rol == CompanyRoles.AdministradorEmpresa)), ct);
    internal Task<List<Guid>> OrganizationIdsAsync(Guid id, CancellationToken ct) => db.Membresias.Where(m => m.UsuarioId == id).Select(m => m.OrganizacionId).ToListAsync(ct);
    internal Task<List<Usuario>> FindAccountsAsync(Guid[] ids, CancellationToken ct) =>
        db.Users.Where(u => ids.Contains(u.Id)).ToListAsync(ct);
    internal Task<List<Membresia>> AccountMembershipsAsync(Guid[] ids, CancellationToken ct) =>
        db.Membresias.AsNoTracking().Include(m => m.Organizacion).Where(m => ids.Contains(m.UsuarioId)).ToListAsync(ct);
    internal async Task<List<(Guid OrganizationId, Guid UserId)>> ActiveAdministratorsAsync(Guid[] organizations, CancellationToken ct)
    {
        var rows = await db.Membresias.AsNoTracking().Where(m => organizations.Contains(m.OrganizacionId) &&
                m.Activa && m.Rol == CompanyRoles.AdministradorEmpresa && m.Usuario.Activo)
            .Select(m => new { m.OrganizacionId, m.UsuarioId }).ToListAsync(ct);
        return rows.Select(m => (m.OrganizacionId, m.UsuarioId)).ToList();
    }
    internal Task<List<Guid>> UsersWithActiveMembershipsAsync(Guid[] ids, CancellationToken ct) =>
        db.Membresias.AsNoTracking().Where(m => ids.Contains(m.UsuarioId) && m.Activa && m.Organizacion.Activa)
            .Select(m => m.UsuarioId).Distinct().ToListAsync(ct);
    internal Task<List<Guid>> OrganizationsWithOtherAdministratorsAsync(Guid[] organizations, Guid[] excludedUsers, CancellationToken ct) =>
        db.Membresias.AsNoTracking().Where(m => organizations.Contains(m.OrganizacionId) &&
            !excludedUsers.Contains(m.UsuarioId) && m.Activa && m.Rol == CompanyRoles.AdministradorEmpresa && m.Usuario.Activo)
            .Select(m => m.OrganizacionId).Distinct().ToListAsync(ct);
}
