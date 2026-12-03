using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Estructura.Dto;
using OrqelithAuth.Modules.Estructura.Entities;
using OrqelithAuth.Modules.Organizaciones.Entities;
using BusinessRoles = OrqelithCommon.Constants.Roles;
using OrqelithCommon.Exceptions;

using System.Collections.Generic;

namespace OrqelithAuth.Modules.Asignaciones.Repository;

public sealed class AsignacionSucursalRepository(AuthDbContext db)
{
    internal sealed record Member(Guid UsuarioId, string Nombre, string Rol, bool Elegible);
    internal Task<bool> ActiveAsync(Guid org, CancellationToken ct) => db.Organizaciones.AnyAsync(o => o.Id == org && o.Activa, ct);
    internal Task<UnidadOrganizacional?> BranchAsync(Guid org, Guid sucursal, CancellationToken ct) => db.UnidadesOrganizacionales.AsNoTracking().SingleOrDefaultAsync(u => u.OrganizacionId == org && u.Id == sucursal && u.Tipo == "sucursal", ct);
    private IQueryable<Membresia> Members(Guid org) =>
        db.Membresias.AsNoTracking().Where(m => m.OrganizacionId == org);

    private static IQueryable<Member> ProjectMembers(IQueryable<Membresia> query) =>
        query.Select(m => new Member(m.UsuarioId, m.Usuario.NombreCompleto, m.Rol,
            m.Activa && m.Usuario.Activo && !m.Usuario.SuspendidoPorOrganizacion &&
            !m.Usuario.CambioContrasenaPendiente &&
            (m.Usuario.EmailConfirmed || m.Usuario.ActivacionAdministrativa)));

    internal Task<Member?> MemberAsync(Guid org, Guid user, CancellationToken ct) =>
        ProjectMembers(Members(org).Where(m => m.UsuarioId == user)).SingleOrDefaultAsync(ct);
    internal async Task<(int Total, List<Member> Members, Dictionary<Guid, AsignacionSucursal> Grants)> PageAsync(Guid org, Guid sucursal, int pagina, int size, CancellationToken ct, Guid? id = null, string? term = null, bool paginated = true)
    {
        var query = Members(org);
        if (id.HasValue)
            query = query.Where(m => m.UsuarioId == id.Value);
        if (term is not null)
            query = query.Where(m => m.Usuario.NombreCompleto.Contains(term));
        var total = paginated ? await query.CountAsync(ct) : 0;
        var ordered = query.OrderBy(m => m.Usuario.NombreCompleto).ThenBy(m => m.UsuarioId);
        var window = paginated ? ordered.Skip((pagina - 1) * size).Take(size + 1) : ordered.Take(size);
        var members = await ProjectMembers(window).ToListAsync(ct);
        var ids = members.Take(size).Select(m => m.UsuarioId).ToArray();
        var grants = await db.AsignacionesSucursal.AsNoTracking().Where(x => x.OrganizacionId == org && x.SucursalId == sucursal && ids.Contains(x.UsuarioId)).ToDictionaryAsync(x => x.UsuarioId, ct);
        return (paginated ? total : members.Count, members, grants);
    }
    internal Task<AsignacionSucursal?> FindAsync(Guid org, Guid sucursal, Guid user, CancellationToken ct) => db.AsignacionesSucursal.SingleOrDefaultAsync(x => x.OrganizacionId == org && x.SucursalId == sucursal && x.UsuarioId == user, ct);
    internal void Add(AsignacionSucursal row) => db.AsignacionesSucursal.Add(row);
    internal void AddAudit(AuditEvent audit) => db.EventosAuditoria.Add(audit);
    internal Task<int> SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
    private IQueryable<UnidadOrganizacional> SucursalesVigentes(Guid org, Guid usuario) =>
        db.UnidadesOrganizacionales.AsNoTracking().Where(u => u.OrganizacionId == org &&
            u.Tipo == "sucursal" && u.Activa &&
            db.AsignacionesSucursal.Any(a => a.OrganizacionId == org && a.UsuarioId == usuario &&
                a.SucursalId == u.Id && a.Activa) &&
            db.Membresias.Any(m => m.OrganizacionId == org && m.UsuarioId == usuario && m.Activa && m.Organizacion.Activa &&
                (m.Rol == BusinessRoles.Operador || m.Rol == BusinessRoles.Consulta) && m.Usuario.Activo && !m.Usuario.SuspendidoPorOrganizacion &&
                !m.Usuario.CambioContrasenaPendiente && (m.Usuario.EmailConfirmed || m.Usuario.ActivacionAdministrativa)));

    public Task<bool> TieneAsignacionVigente(Guid org, Guid usuario, Guid sucursal, CancellationToken ct) =>
        SucursalesVigentes(org, usuario).AnyAsync(u => u.Id == sucursal, ct);

    internal async Task<(int Total, List<SucursalPropiaDto> Rows)> OwnPageAsync(Guid org, Guid usuario, int pagina, int size, CancellationToken ct, Guid? id = null, string? term = null, bool paginated = true)
    {
        var query = SucursalesVigentes(org, usuario);
        if (id.HasValue)
            query = query.Where(u => u.Id == id.Value);
        if (term is not null)
            query = query.Where(u => u.Codigo.Contains(term) || u.Nombre.Contains(term));
        var total = paginated ? await query.CountAsync(ct) : 0;
        var ordered = query.OrderBy(u => u.Codigo).ThenBy(u => u.Id);
        var window = paginated ? ordered.Skip((pagina - 1) * size).Take(size + 1) : ordered.Take(size);
        var rows = await window.Select(u => new SucursalPropiaDto(u.Id, u.Codigo, u.Nombre)).ToListAsync(ct);
        return (paginated ? total : rows.Count, rows);
    }
}
