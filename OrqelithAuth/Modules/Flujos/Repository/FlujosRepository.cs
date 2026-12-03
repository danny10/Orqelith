using System;
using System.Data;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Flujos.Dto;
using OrqelithAuth.Modules.Flujos.Entities;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Estructura.Services;
using BusinessRoles = OrqelithCommon.Constants.Roles;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

using Microsoft.EntityFrameworkCore.Storage;

namespace OrqelithAuth.Modules.Flujos.Repository;

public sealed class FlujosRepository(AuthDbContext db)
{
    private IQueryable<Membresia> Eligible(Guid org) => db.Membresias.AsNoTracking().Where(m => m.OrganizacionId == org && m.Activa && m.Organizacion.Activa &&
        m.Usuario.Activo && !m.Usuario.SuspendidoPorOrganizacion && !m.Usuario.CuentaPersonal && !m.Usuario.CambioContrasenaPendiente &&
        (m.Usuario.EmailConfirmed || m.Usuario.ActivacionAdministrativa) && (m.Rol == BusinessRoles.AdministradorEmpresa || m.Rol == BusinessRoles.Operador));
    internal sealed record Reviewer(string Rol, string Permisos);
    internal Task<bool> ActiveAsync(Guid org, CancellationToken ct) => db.Organizaciones.AnyAsync(o => o.Id == org && o.Activa, ct);
    internal Task<Reviewer?> ReviewerAsync(Guid org, Guid id, CancellationToken ct) => Eligible(org).Where(m => m.UsuarioId == id).Select(m => new Reviewer(m.Rol, m.Permisos)).SingleOrDefaultAsync(ct);
    internal Task<bool> PausedAsync(Guid org, CancellationToken ct) => db.ModulosOrganizacion.AsNoTracking().AnyAsync(m => m.OrganizacionId == org && m.ModuloCodigo == BusinessModules.Flujos && !m.AdmiteAltas, ct);
    internal async Task<(int Total, List<ReglaFlujo> Rows)> RulesAsync(Guid org, bool admin, string? term, int skip, int size, CancellationToken ct, string? code = null, bool? active = null, bool paginated = true)
    {
        var q = db.ReglasFlujo.AsNoTracking().Where(r => r.OrganizacionId == org && (admin || r.Activa));
        if (term is not null)
            q = q.Where(r => r.Codigo.Contains(term) || r.Nombre.Contains(term));
        if (code is not null)
            q = q.Where(r => r.Codigo == code);
        if (active.HasValue)
            q = q.Where(r => r.Activa == active.Value);
        var total = paginated ? await q.CountAsync(ct) : 0;
        var sorted = q.OrderBy(r => r.Codigo);
        var rows = await (paginated ? sorted.Skip(skip).Take(size + 1) : sorted.Take(size)).ToListAsync(ct);
        return (paginated ? total : rows.Count, rows);
    }
    internal async Task<(int Total, List<SolicitudFlujo> Rows)> RequestsAsync(Guid org, Guid actor, bool admin, string? term, string? estado, int skip, int size, CancellationToken ct, Guid? id = null, bool paginated = true)
    {
        var q = db.SolicitudesFlujo.AsNoTracking().Where(s => s.OrganizacionId == org && (admin || s.SolicitanteId == actor || s.ResponsableId == actor || s.PrimerAprobadorId == actor));
        if (term is not null)
            q = q.Where(s => s.Titulo.Contains(term) || s.ReglaNombre.Contains(term));
        if (estado is not null)
            q = q.Where(s => s.Estado == estado);
        if (id.HasValue)
            q = q.Where(s => s.Id == id.Value);
        var total = paginated ? await q.CountAsync(ct) : 0;
        var sorted = q.OrderByDescending(s => s.CreadaUtc).ThenBy(s => s.Id);
        var rows = await (paginated ? sorted.Skip(skip).Take(size + 1) : sorted.Take(size)).ToListAsync(ct);
        return (paginated ? total : rows.Count, rows);
    }
    internal async Task<(int Total, ResponsableDto[] Rows)> ReviewersAsync(Guid org, int skip, int size, CancellationToken ct, Guid? id = null, string? term = null, bool paginated = true)
    {
        var query = Eligible(org).Where(m => m.Rol == BusinessRoles.AdministradorEmpresa || ("," + m.Permisos + ",").Contains("," + Permissions.FlujosResolver + ","));
        if (id.HasValue)
            query = query.Where(m => m.UsuarioId == id.Value);
        if (term is not null)
            query = query.Where(m => m.Usuario.NombreCompleto.Contains(term));
        var total = paginated ? await query.CountAsync(ct) : 0;
        var sorted = query.OrderBy(m => m.Usuario.NombreCompleto).ThenBy(m => m.UsuarioId);
        var rows = await (paginated ? sorted.Skip(skip).Take(size + 1) : sorted.Take(size)).Select(m => new ResponsableDto(m.UsuarioId, m.Usuario.NombreCompleto, m.Rol)).ToArrayAsync(ct);
        return (paginated ? total : rows.Length, rows);
    }
    internal Task<Dictionary<Guid, string>> NamesAsync(Guid[] ids, CancellationToken ct) => db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.NombreCompleto, ct);
    internal Task<ReglaFlujo?> RuleAsync(Guid org, string code, bool tracked, CancellationToken ct) => (tracked ? db.ReglasFlujo : db.ReglasFlujo.AsNoTracking()).SingleOrDefaultAsync(r => r.OrganizacionId == org && r.Codigo == code, ct);
    internal Task<SolicitudFlujo?> RequestAsync(Guid org, Guid id, Guid? requester, CancellationToken ct) => db.SolicitudesFlujo.AsNoTracking().SingleOrDefaultAsync(s => s.OrganizacionId == org && s.Id == id && (!requester.HasValue || s.SolicitanteId == requester.Value), ct);
    internal Task<SolicitudFlujo?> DecisionAsync(Guid org, Guid id, Guid actor, bool admin, CancellationToken ct) => db.SolicitudesFlujo.SingleOrDefaultAsync(s => s.OrganizacionId == org && s.Id == id && (admin || s.SolicitanteId == actor || s.ResponsableId == actor), ct);
    internal Task<string?> OriginLinkAsync(Guid org, string key, CancellationToken ct) => db.EventosAuditoria.AsNoTracking().Where(e => e.OrganizacionId == org && e.Accion == "flujo.solicitud.reemitida" && e.EntidadId == key).Select(e => e.Referencia).SingleOrDefaultAsync(ct);
    internal Task<bool> OriginMatchesAsync(Guid org, Guid id, Guid actor, Guid? version, CancellationToken ct) => db.SolicitudesFlujo.AsNoTracking().AnyAsync(s => s.OrganizacionId == org && s.Id == id && s.SolicitanteId == actor && s.Version == version, ct);
    internal Task<bool> ReissuedAsync(Guid org, string key, CancellationToken ct) => db.EventosAuditoria.AnyAsync(e => e.OrganizacionId == org && e.Accion == "flujo.solicitud.reemitida" && e.Referencia == key, ct);
    internal void Add(ReglaFlujo row) => db.ReglasFlujo.Add(row);
    internal void Add(SolicitudFlujo row) => db.SolicitudesFlujo.Add(row);
    internal void AddAudit(AuditEvent audit) => db.EventosAuditoria.Add(audit);
    internal Task<IDbContextTransaction> BeginAsync(CancellationToken ct) => db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
    internal Task<int> SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
