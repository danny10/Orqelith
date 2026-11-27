using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using CompanyRoles = OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.Organizaciones.Services;

public sealed partial class OrganizacionesService
{
    private sealed record StatePlan(List<Organizacion> Organizations, List<Usuario> Affected, HashSet<Guid> Available, ImpactoOrganizacionesDto Impact);

    private async Task<StatePlan> PlanState(LoteOrganizacionesDto dto, ClaimsPrincipal actor, CancellationToken ct)
    {
        GlobalOnly(actor);
        if (dto.Seleccion is null || dto.Seleccion.Length is < 1 or > 100 || dto.Seleccion.Any(x => x is null || x.Id == Guid.Empty || string.IsNullOrWhiteSpace(x.RowVersion)) || dto.Seleccion.Select(x => x.Id).Distinct().Count() != dto.Seleccion.Length)
            throw new BusinessException("Selecciona entre 1 y 100 organizaciones distintas.");
        var ids = dto.Seleccion.Select(x => x.Id).ToArray();
        var orgs = await db.Organizaciones.Where(o => ids.Contains(o.Id)).OrderBy(o => o.Id).ToListAsync(ct);
        if (orgs.Count != ids.Length)
            throw new NotFoundException("Una organización no existe.");
        foreach (var org in orgs)
        {
            Version(org, dto.Seleccion.Single(x => x.Id == org.Id).RowVersion);
            if (org.Activa == dto.Activa)
                throw new ConflictException("Una organización ya tiene el estado solicitado. Actualiza el listado.");
        }
        var globalIds = db.UserRoles.Where(r => db.Roles.Any(role => role.Id == r.RoleId && role.NormalizedName == "ADMINISTRADORGLOBAL")).Select(r => r.UserId);
        var impactedIds = db.Membresias.Where(m => ids.Contains(m.OrganizacionId) && m.Activa).Select(m => m.UsuarioId);
        var affected = await db.Users.Where(u => impactedIds.Contains(u.Id) && !globalIds.Contains(u.Id)).OrderBy(u => u.Id).ToListAsync(ct);
        var affectedIds = affected.Select(u => u.Id).ToArray();
        var available = (await db.Membresias.Where(m => affectedIds.Contains(m.UsuarioId) && m.Activa && (ids.Contains(m.OrganizacionId) ? dto.Activa : m.Organizacion.Activa)).Select(m => m.UsuarioId).Distinct().ToListAsync(ct)).ToHashSet();
        if (dto.Activa)
        {
            // A manually disabled administrator is never reactivated by this operation.
            var viable = await db.Membresias.Where(m => ids.Contains(m.OrganizacionId) && m.Activa && m.Rol == CompanyRoles.AdministradorEmpresa && (m.Usuario.Activo || m.Usuario.SuspendidoPorOrganizacion)).Select(m => m.OrganizacionId).Distinct().ToListAsync(ct);
            if (viable.Count != ids.Length)
                throw new ConflictException("Cada organización necesita un administrador habilitado o suspendido por organización. Global puede crear un administrador nuevo desde Administrar usuarios sin habilitar la empresa.");
        }
        return new(orgs, affected, available, new(ids.Length, affected.Count,
            affected.Count(u => u.Activo && !available.Contains(u.Id)),
            affected.Count(u => u.Activo && available.Contains(u.Id)),
            affected.Count(u => !u.Activo && u.SuspendidoPorOrganizacion && available.Contains(u.Id))));
    }

    private async Task SuspendNewAccount(Usuario user, Guid orgId, ClaimsPrincipal actor, string trace, string reason)
    {
        var before = new
        {
            user.Activo,
            user.SuspendidoPorOrganizacion
        };
        user.Activo = false;
        user.SuspendidoPorOrganizacion = true;
        if (!(await users.UpdateAsync(user)).Succeeded)
            throw new ConflictException("No se pudo suspender la cuenta inicial.");
        Audit(actor, orgId, "Usuario", user.Id, "USUARIO_SUSPENDIDO_POR_ORGANIZACION", before, new
        {
            user.Activo,
            user.SuspendidoPorOrganizacion
        }, trace, reason);
    }

    public async Task<ImpactoOrganizacionesDto> PreviewState(LoteOrganizacionesDto dto, ClaimsPrincipal actor, CancellationToken ct)
    {
        GlobalOnly(actor);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var plan = await PlanState(dto, actor, ct);
        await tx.CommitAsync(ct);
        return plan.Impact;
    }

    public async Task<LoteOrganizacionesResultadoDto> BatchState(LoteOrganizacionesDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        GlobalOnly(actor);
        if (string.IsNullOrWhiteSpace(dto.Motivo) || dto.Motivo.Length > 500)
            throw new BusinessException("Motivo obligatorio (máximo 500 caracteres).");
        var reason = dto.Motivo.Trim();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var plan = await PlanState(dto, actor, ct);
        var ids = plan.Organizations.Select(o => o.Id).ToArray();
        var now = DateTimeOffset.UtcNow;
        foreach (var org in plan.Organizations)
        {
            var before = OrganizacionDatos.Administrative(org);
            org.Activa = dto.Activa;
            org.ActualizadaUtc = now;
            org.DesactivadaUtc = dto.Activa ? null : now;
            org.DesactivadaPor = dto.Activa ? null : actor.RequiredUserId();
            org.MotivoDesactivacion = dto.Activa ? null : reason;
            Audit(actor, org.Id, "Organizacion", org.Id, dto.Activa ? "ORGANIZACION_REACTIVADA" : "ORGANIZACION_DESACTIVADA", before, OrganizacionDatos.Administrative(org), trace, reason);
        }
        var disabledIds = new List<Guid>();
        foreach (var user in plan.Affected)
        {
            var hasAccess = plan.Available.Contains(user.Id);
            if (hasAccess && (!user.SuspendidoPorOrganizacion || user.Activo) || !hasAccess && !user.Activo)
                continue;
            var before = new
            {
                user.Activo,
                user.SuspendidoPorOrganizacion
            };
            user.Activo = hasAccess;
            user.SuspendidoPorOrganizacion = !hasAccess;
            // Change concurrency stamp even for state changes outside Identity's normal update path.
            user.ConcurrencyStamp = Guid.NewGuid().ToString();
            if (!hasAccess)
                disabledIds.Add(user.Id);
            var orgIds = await db.Membresias.Where(m => m.UsuarioId == user.Id && m.Activa && ids.Contains(m.OrganizacionId)).Select(m => m.OrganizacionId).ToListAsync(ct);
            foreach (var orgId in orgIds)
                Audit(actor, orgId, "Usuario", user.Id, hasAccess ? "USUARIO_REACTIVADO_POR_ORGANIZACION" : "USUARIO_SUSPENDIDO_POR_ORGANIZACION", before, new
                {
                    user.Activo,
                    user.SuspendidoPorOrganizacion
                }, trace, reason);
        }
        await Save(ct);
        var revoked = 0;
        if (!dto.Activa)
            revoked = await db.RefreshTokens.Where(r => r.RevocadoUtc == null && ((r.OrganizacionId.HasValue && ids.Contains(r.OrganizacionId.Value)) || disabledIds.Contains(r.UsuarioId)))
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.RevocadoUtc, (DateTimeOffset?)now), ct);
        await tx.CommitAsync(ct);
        return new(plan.Impact, revoked, plan.Organizations.Select(OrganizacionDatos.Administrative).ToArray());
    }
}
