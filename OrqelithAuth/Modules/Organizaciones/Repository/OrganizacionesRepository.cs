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

namespace OrqelithAuth.Modules.Organizaciones.Repository;

public sealed class OrganizacionesRepository(AuthDbContext db, TimeProvider? clock = null)
{
    internal Task<IDbContextTransaction> BeginAsync(CancellationToken ct) => db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
    internal Task<int> SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
    internal void AddAudit(AuditEvent audit) => db.EventosAuditoria.Add(audit);
    internal Task<int> RevokeAsync(Guid user, CancellationToken ct)
    {
        var now = (clock ?? TimeProvider.System).GetUtcNow();
        return db.RefreshTokens.Where(r => r.UsuarioId == user && r.RevocadoUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RevocadoUtc, (DateTimeOffset?)now), ct);
    }

    private IQueryable<OrganizacionItem> Ordered(OrganizacionesListRequestDto request)
    {
        var (campo, asc) = ListRules.ValidateSort(request, "nombre", "nombre", "creadaUtc", "activa", "nit", "ciudad", "actualizadaUtc", "usuarios");
        var search = ListRules.Text(request.Busqueda ?? request.Nombre, 250);
        var pais = ListRules.Text(request.Pais, 2);
        var ciudad = ListRules.Text(request.Ciudad, 100);
        var moneda = ListRules.Text(request.Moneda, 3);
        var tipo = ListRules.Text(request.TipoIdentificacion, 20);
        var ids = request.Ids;
        if (ids is not null && (ids.Length is < 1 or > PageBounds.MaximumSize || ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length))
            throw new BusinessException("Selecciona entre 1 y 100 organizaciones distintas.");
        var query = db.Organizaciones.AsNoTracking();
        if (ids is not null)
            query = query.Where(o => ids.Contains(o.Id));
        if (request.Id.HasValue)
            query = query.Where(o => o.Id == request.Id.Value);
        if (search is not null)
        {
            var nit = System.Text.RegularExpressions.Regex.Replace(search, @"[\s.\-]", "");
            query = query.Where(o => o.Nombre.Contains(search) || (o.RazonSocial != null && o.RazonSocial.Contains(search)) ||
                (o.NombreComercial != null && o.NombreComercial.Contains(search)) || (o.CorreoCorporativo != null && o.CorreoCorporativo.Contains(search)) ||
                (nit != "" && o.NumeroIdentificacion != null && o.NumeroIdentificacion.Contains(nit)));
        }
        if (request.Activa.HasValue)
            query = query.Where(o => o.Activa == request.Activa.Value);
        if (pais != null)
            query = query.Where(o => o.Pais == pais);
        if (ciudad != null)
            query = query.Where(o => o.Ciudad == ciudad);
        if (moneda != null)
            query = query.Where(o => o.Moneda == moneda);
        if (tipo != null)
            query = query.Where(o => o.TipoIdentificacion == tipo);
        var ordered = campo switch
        {
            "creadautc" => asc ? query.OrderBy(o => o.CreadaUtc) : query.OrderByDescending(o => o.CreadaUtc),
            "actualizadautc" => asc ? query.OrderBy(o => o.ActualizadaUtc) : query.OrderByDescending(o => o.ActualizadaUtc),
            "activa" => asc ? query.OrderBy(o => o.Activa) : query.OrderByDescending(o => o.Activa),
            "nit" => asc ? query.OrderBy(o => o.NumeroIdentificacion) : query.OrderByDescending(o => o.NumeroIdentificacion),
            "ciudad" => asc ? query.OrderBy(o => o.Ciudad) : query.OrderByDescending(o => o.Ciudad),
            "usuarios" => asc ? query.OrderBy(o => db.Membresias.Count(m => m.OrganizacionId == o.Id && m.Activa)) : query.OrderByDescending(o => db.Membresias.Count(m => m.OrganizacionId == o.Id && m.Activa)),
            _ => asc ? query.OrderBy(o => o.Nombre) : query.OrderByDescending(o => o.Nombre)
        };
        return ordered.ThenBy(o => o.Id)
            .Select(o => new OrganizacionItem(o.Id, o.Nombre, o.Activa, o.RazonSocial, o.NumeroIdentificacion,
                o.CorreoCorporativo, o.Ciudad, o.Pais, o.Moneda, o.CreadaUtc, o.ActualizadaUtc,
                db.Membresias.Count(m => m.OrganizacionId == o.Id && m.Activa), o.RowVersion));
    }

    public async Task<IReadOnlyList<OrganizacionItem>> GetAsync(OrganizacionesListRequestDto request, CancellationToken ct) =>
        await Ordered(request).Take(PageBounds.MaximumSize).ToListAsync(ct);

    public async Task<OrganizacionPaginaDto> List(OrganizacionesListRequestDto request, CancellationToken ct)
    {
        PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var query = Ordered(request);
        var count = await query.CountAsync(ct);
        var result = await query.Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina).ToListAsync(ct);
        var all = db.Organizaciones.AsNoTracking();
        var total = await all.CountAsync(ct);
        var activas = await all.CountAsync(o => o.Activa, ct);
        return new OrganizacionPaginaDto(request.Pagina, request.TamanoPagina, count, count == 0 ? 0 : (count - 1) / request.TamanoPagina + 1, result, new OrganizacionResumenDto(total, activas, total - activas));
    }

    public async Task<PagedResponseDto<MisOrganizacionesItemDto>> Mias(MisOrganizacionesListRequestDto request, Guid userId, CancellationToken ct, bool paginated = true)
    {
        if (paginated)
            PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var (campo, asc) = ListRules.ValidateSort(request, "nombre", "nombre", "rol");
        var nombre = ListRules.Text(request.Nombre, 180);
        var rol = ListRules.Text(request.Rol, 40);
        var query = db.Membresias.AsNoTracking().Where(m =>
            m.UsuarioId == userId && m.Activa && m.Organizacion.Activa && (!request.Id.HasValue || m.OrganizacionId == request.Id.Value));
        if (nombre is not null)
            query = query.Where(m => m.Organizacion.Nombre.Contains(nombre));
        if (rol is not null)
            query = query.Where(m => m.Rol == rol);
        var total = paginated ? await query.CountAsync(ct) : 0;
        var ordered = campo == "rol"
            ? (asc ? query.OrderBy(m => m.Rol) : query.OrderByDescending(m => m.Rol))
            : (asc ? query.OrderBy(m => m.Organizacion.Nombre) : query.OrderByDescending(m => m.Organizacion.Nombre));
        var sorted = ordered.ThenBy(m => m.OrganizacionId);
        var window = paginated ? sorted.Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina) : sorted.Take(PageBounds.MaximumSize);
        var items = await window
            .Select(m => new MisOrganizacionesItemDto(m.OrganizacionId, m.Organizacion.Nombre, m.Rol, m.Permisos))
            .ToListAsync(ct);
        return PagedResponseDto<MisOrganizacionesItemDto>.Create(paginated ? request.Pagina : 1, paginated ? request.TamanoPagina : PageBounds.MaximumSize, paginated ? total : items.Count, items);
    }
    internal Task<Organizacion?> FindAsync(Guid id, CancellationToken ct) => db.Organizaciones.SingleOrDefaultAsync(o => o.Id == id, ct);
    internal Task<string?> RoleAsync(Guid orgId, Guid userId, CancellationToken ct) => db.Membresias.Where(m => m.OrganizacionId == orgId && m.UsuarioId == userId && m.Activa).Select(m => m.Rol).SingleOrDefaultAsync(ct);
    internal Task<int> AvailableAsync(Guid userId, CancellationToken ct) => db.Membresias.CountAsync(m => m.UsuarioId == userId && m.Activa && m.Organizacion.Activa, ct);
    internal void SetVersion(Organizacion org, byte[] version) => db.Entry(org).Property(o => o.RowVersion).OriginalValue = version;
    internal Task<bool> IdentificationExistsAsync(Organizacion org, CancellationToken ct) => db.Organizaciones.AnyAsync(o => o.Id != org.Id && o.Pais == org.Pais && o.TipoIdentificacion == org.TipoIdentificacion && o.NumeroIdentificacion == org.NumeroIdentificacion, ct);
    internal void Add(Organizacion org) => db.Organizaciones.Add(org);
    internal void AddMember(Membresia member) => db.Membresias.Add(member);
    internal Task<List<Organizacion>> FindSelectedAsync(Guid[] ids, CancellationToken ct) => db.Organizaciones.Where(o => ids.Contains(o.Id)).OrderBy(o => o.Id).ToListAsync(ct);
    internal Task<List<Usuario>> AffectedAsync(Guid[] ids, CancellationToken ct)
    {
        var globalIds = db.UserRoles.Where(r => db.Roles.Any(role => role.Id == r.RoleId && role.NormalizedName == "ADMINISTRADORGLOBAL")).Select(r => r.UserId);
        var impactedIds = db.Membresias.Where(m => ids.Contains(m.OrganizacionId) && m.Activa).Select(m => m.UsuarioId);
        return db.Users.Where(u => impactedIds.Contains(u.Id) && !globalIds.Contains(u.Id)).OrderBy(u => u.Id).ToListAsync(ct);
    }
    internal async Task<HashSet<Guid>> AvailableAfterAsync(Guid[] affectedIds, Guid[] ids, bool active, CancellationToken ct) => (await db.Membresias.Where(m => affectedIds.Contains(m.UsuarioId) && m.Activa && (ids.Contains(m.OrganizacionId) ? active : m.Organizacion.Activa)).Select(m => m.UsuarioId).Distinct().ToListAsync(ct)).ToHashSet();
    internal Task<int> ViableAdministratorsAsync(Guid[] ids, CancellationToken ct) => db.Membresias.Where(m => ids.Contains(m.OrganizacionId) && m.Activa && m.Rol == CompanyRoles.AdministradorEmpresa && (m.Usuario.Activo || m.Usuario.SuspendidoPorOrganizacion)).Select(m => m.OrganizacionId).Distinct().CountAsync(ct);
    internal async Task<ILookup<Guid, Guid>> ActiveMembershipsAsync(Guid[] userIds, Guid[] orgIds, CancellationToken ct)
    {
        var rows = await db.Membresias.AsNoTracking().Where(m => userIds.Contains(m.UsuarioId) && m.Activa && orgIds.Contains(m.OrganizacionId)).Select(m => new { m.UsuarioId, m.OrganizacionId }).ToListAsync(ct);
        return rows.ToLookup(m => m.UsuarioId, m => m.OrganizacionId);
    }
    internal Task<int> RevokeOrganizationsAsync(Guid[] ids, List<Guid> disabledIds, DateTimeOffset now, CancellationToken ct) => db.RefreshTokens.Where(r => r.RevocadoUtc == null && ((r.OrganizacionId.HasValue && ids.Contains(r.OrganizacionId.Value)) || disabledIds.Contains(r.UsuarioId))).ExecuteUpdateAsync(s => s.SetProperty(r => r.RevocadoUtc, (DateTimeOffset?)now), ct);
}
