using OrqelithCommon.Helpers;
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
using static OrqelithAuth.Modules.Auth.Rules.AdministrativePrincipal;
using OrqelithAuth.Modules.Auditoria.Mapper;
using OrqelithAuth.Modules.Organizaciones.Repository;

namespace OrqelithAuth.Modules.Organizaciones.Services;

public sealed class OrganizacionesService(OrganizacionesRepository repository, AccountProvisioningService provisioning, TimeProvider? clock = null) : IOrganizacionesService
{
    internal async Task<Organizacion> Access(Guid orgId, ClaimsPrincipal actor, bool write, CancellationToken ct)
    {
        if (!Global(actor) && Context(actor) != orgId)
            throw new NotFoundException("Organización no encontrada.");
        var org = await repository.FindAsync(orgId, ct) ?? throw new NotFoundException("Organización no encontrada.");
        if (Global(actor))
        {
            if (!Mfa(actor))
                throw new ForbiddenAppException("Activa MFA para administrar organizaciones.");
            return org;
        }
        var role = await repository.RoleAsync(orgId, actor.RequiredUserId(), ct);
        if (!org.Activa || role is not (CompanyRoles.AdministradorEmpresa or CompanyRoles.Operador or CompanyRoles.Consulta))
            throw new NotFoundException("Organización no disponible.");
        if (write && role != CompanyRoles.AdministradorEmpresa)
            throw new ForbiddenAppException("No autorizado para modificar la organización.");
        return org;
    }

    public async Task AuthorizeAudit(Guid orgId, ClaimsPrincipal actor, CancellationToken ct)
    {
        GlobalOnly(actor);
        await Access(orgId, actor, true, ct);
    }

    public async Task<OrganizacionDetalleDto> Detail(Guid orgId, ClaimsPrincipal actor, CancellationToken ct)
    {
        var org = await Access(orgId, actor, false, ct);
        var edit = Global(actor) || actor.IsInRole(CompanyRoles.AdministradorEmpresa);
        var available = Global(actor) ? 0 : await repository.AvailableAsync(actor.RequiredUserId(), ct);
        return new OrganizacionDetalleDto(edit ? OrganizacionDatos.Administrative(org) : OrganizacionDatos.Public(org), edit, available);
    }

    public Task<OrganizacionPaginaDto> List(OrganizacionesListRequestDto request, ClaimsPrincipal actor, CancellationToken ct)
    {
        GlobalOnly(actor);
        return repository.List(request, ct);
    }
    public async Task<IReadOnlyList<OrganizacionItem>> GetAsync(OrganizacionesListRequestDto request, ClaimsPrincipal actor, CancellationToken ct)
    {
        GlobalOnly(actor);
        return await repository.GetAsync(request, ct);
    }

    public Task<PagedResponseDto<MisOrganizacionesItemDto>> Mias(MisOrganizacionesListRequestDto request, ClaimsPrincipal actor, CancellationToken ct) => repository.Mias(request, actor.RequiredUserId(), ct);

    public async Task<IReadOnlyList<MisOrganizacionesItemDto>> GetOwnAsync(MisOrganizacionesListRequestDto request, ClaimsPrincipal actor, CancellationToken ct) =>
        (await repository.Mias(request, actor.RequiredUserId(), ct, paginated: false)).Registros;

    private Task Save(CancellationToken ct) =>
        AdministrativeSave.ExecuteAsync(repository.SaveChangesAsync, ct);

    private void Version(Organizacion org, string expected)
    {
        byte[] version;
        try
        {
            version = Convert.FromBase64String(expected);
        }
        catch (FormatException)
        {
            throw new BusinessException("Versión de registro inválida.");
        }
        if (version.Length != 8)
            throw new BusinessException("Versión de registro inválida.");
        if (!version.SequenceEqual(org.RowVersion))
            throw new ConflictException("Los datos cambiaron. Actualiza la información.");
        repository.SetVersion(org, version);
    }

    private async Task Unique(Organizacion org, CancellationToken ct)
    {
        if (org.NumeroIdentificacion != null && await repository.IdentificationExistsAsync(org, ct))
            throw new ConflictException("Ya existe una organización con esa identificación.");
    }

    private void Audit(ClaimsPrincipal actor, Guid? org, string entity, Guid entityId, string action, object? before, object after, string trace, string? motivo = null) =>
        repository.AddAudit(AdministrativeAuditMapper.Create(actor, org, entity, entityId, action, before, after, trace, motivo, clock));

    public async Task<AltaOrganizacionResultadoDto> Create(AltaOrganizacionDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        GlobalOnly(actor);
        ValidateNewAdministrators(dto.Administradores);
        OrganizacionDatos.ValidateCreation(dto.Datos);
        await using var tx = await repository.BeginAsync(ct);
        var org = new Organizacion { Activa = dto.Activa, CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow() };
        OrganizacionDatos.Apply(org, dto.Datos);
        await Unique(org, ct);
        if (!org.Activa)
        {
            org.DesactivadaUtc = (clock ?? TimeProvider.System).GetUtcNow();
            org.DesactivadaPor = actor.RequiredUserId();
            org.MotivoDesactivacion = "Creación inicialmente inactiva.";
        }
        var accounts = new System.Collections.Generic.List<(Usuario User, bool Invite)>();
        repository.Add(org);
        Audit(actor, org.Id, "Organizacion", org.Id, "ORGANIZACION_CREADA", null, OrganizacionDatos.Administrative(org), trace);
        foreach (var admin in dto.Administradores)
        {
            var (user, _) = await provisioning.Provision(admin);
            accounts.Add((user, admin.EnviarInvitacion));
            if (!org.Activa)
                await provisioning.SuspendNewAccount(user, org.Id, actor, trace, "Creación inicialmente inactiva.");
            repository.AddMember(new Membresia
            {
                OrganizacionId = org.Id,
                UsuarioId = user.Id,
                Rol = CompanyRoles.AdministradorEmpresa,
                Activa = true
            });
            Audit(actor, org.Id, "Usuario", user.Id, "USUARIO_CREADO", null, new
            {
                user.Id,
                user.Email,
                user.NombreCompleto,
                PerfilPersonalRegistrado = true,
                user.ActivacionAdministrativa,
                user.CambioContrasenaPendiente
            }, trace);
            if (user.ActivacionAdministrativa)
                Audit(actor, org.Id, "Usuario", user.Id, "ACTIVACION_ADMINISTRATIVA", null, new
                {
                    user.CambioContrasenaPendiente,
                    user.EmailConfirmed
                }, trace);
            Audit(actor, org.Id, "Membresia", user.Id, "MEMBRESIA_CREADA", null, new
            {
                Rol = CompanyRoles.AdministradorEmpresa,
                Activa = true
            }, trace);
        }
        await Save(ct);
        await tx.CommitAsync(ct);
        var results = new System.Collections.Generic.List<AdministradorCreadoDto>();
        foreach (var account in accounts)
            results.Add(new AdministradorCreadoDto(account.User.Id, await provisioning.Invite(account.User, account.Invite)));
        bool? invitation = results.Any(r => r.InvitacionEnviada == false) ? false : results.Any(r => r.InvitacionEnviada == true) ? true : null;
        return new AltaOrganizacionResultadoDto(org.Id, org.Nombre, results, invitation);
    }

    public static void ValidateNewAdministrators(AltaUsuarioOrganizacionDto[]? admins)
    {
        if (admins is null || admins.Length is < 1 or > 50 || admins.Any(a => a is null || a.VincularExistente))
            throw new BusinessException("Registra entre 1 y 50 administradores nuevos. Las cuentas existentes se asignan desde Usuarios.");
        if (admins.Any(a => string.IsNullOrWhiteSpace(a.Email)) || admins.Select(a => a.Email.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != admins.Length)
            throw new BusinessException("Los correos de administradores deben ser únicos y obligatorios.");
    }

    public async Task<OrganizacionDetalleDto> Update(Guid id, ActualizarOrganizacionDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        await using var tx = await repository.BeginAsync(ct);
        var org = await Access(id, actor, true, ct);
        Version(org, dto.RowVersion);
        var before = OrganizacionDatos.Administrative(org);
        OrganizacionDatos.Apply(org, OrganizacionDatos.Merge(org, dto.Datos));
        await Unique(org, ct);
        org.ActualizadaUtc = (clock ?? TimeProvider.System).GetUtcNow();
        Audit(actor, id, "Organizacion", id, "ORGANIZACION_ACTUALIZADA", before, OrganizacionDatos.Administrative(org), trace);
        await Save(ct);
        await tx.CommitAsync(ct);
        return new OrganizacionDetalleDto(OrganizacionDatos.Administrative(org), true);
    }

    public async Task<OrganizacionEstadoResultadoDto> State(Guid id, EstadoOrganizacionDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        var result = await BatchState(new(new[] { new OrganizacionSeleccionDto(id, dto.RowVersion) }, dto.Activa, dto.Motivo), actor, trace, ct);
        return new(result.Organizaciones.Single(), true, result.SesionesRevocadas);
    }

    private sealed record StatePlan(List<Organizacion> Organizations, List<Usuario> Affected, HashSet<Guid> Available, ImpactoOrganizacionesDto Impact);

    private async Task<StatePlan> PlanState(LoteOrganizacionesDto dto, ClaimsPrincipal actor, CancellationToken ct)
    {
        GlobalOnly(actor);
        if (dto.Seleccion is null || dto.Seleccion.Length is < 1 or > 100 || dto.Seleccion.Any(x => x is null || x.Id == Guid.Empty || string.IsNullOrWhiteSpace(x.RowVersion)) || dto.Seleccion.Select(x => x.Id).Distinct().Count() != dto.Seleccion.Length)
            throw new BusinessException("Selecciona entre 1 y 100 organizaciones distintas.");
        var ids = dto.Seleccion.Select(x => x.Id).ToArray();
        var orgs = await repository.FindSelectedAsync(ids, ct);
        if (orgs.Count != ids.Length)
            throw new NotFoundException("Una organización no existe.");
        foreach (var org in orgs)
        {
            Version(org, dto.Seleccion.Single(x => x.Id == org.Id).RowVersion);
            if (org.Activa == dto.Activa)
                throw new ConflictException("Una organización ya tiene el estado solicitado. Actualiza el listado.");
        }
        var affected = await repository.AffectedAsync(ids, ct);
        var affectedIds = affected.Select(u => u.Id).ToArray();
        var available = await repository.AvailableAfterAsync(affectedIds, ids, dto.Activa, ct);
        if (dto.Activa)
        {
            // A manually disabled administrator is never reactivated by this operation.
            var viable = await repository.ViableAdministratorsAsync(ids, ct);
            if (viable != ids.Length)
                throw new ConflictException("Cada organización necesita un administrador habilitado o suspendido por organización. Global puede crear un administrador nuevo desde Administrar usuarios sin habilitar la empresa.");
        }
        return new(orgs, affected, available, new(ids.Length, affected.Count,
            affected.Count(u => u.Activo && !available.Contains(u.Id)),
            affected.Count(u => u.Activo && available.Contains(u.Id)),
            affected.Count(u => !u.Activo && u.SuspendidoPorOrganizacion && available.Contains(u.Id))));
    }

    public async Task<ImpactoOrganizacionesDto> PreviewState(LoteOrganizacionesDto dto, ClaimsPrincipal actor, CancellationToken ct)
    {
        GlobalOnly(actor);
        await using var tx = await repository.BeginAsync(ct);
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
        await using var tx = await repository.BeginAsync(ct);
        var plan = await PlanState(dto, actor, ct);
        var ids = plan.Organizations.Select(o => o.Id).ToArray();
        var now = (clock ?? TimeProvider.System).GetUtcNow();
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
        var activeMemberships = await repository.ActiveMembershipsAsync(plan.Affected.Select(u => u.Id).ToArray(), ids, ct);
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
            foreach (var orgId in activeMemberships[user.Id])
                Audit(actor, orgId, "Usuario", user.Id, hasAccess ? "USUARIO_REACTIVADO_POR_ORGANIZACION" : "USUARIO_SUSPENDIDO_POR_ORGANIZACION", before, new
                {
                    user.Activo,
                    user.SuspendidoPorOrganizacion
                }, trace, reason);
        }
        await Save(ct);
        var revoked = 0;
        if (!dto.Activa)
            revoked = await repository.RevokeOrganizationsAsync(ids, disabledIds, now, ct);
        await tx.CommitAsync(ct);
        return new(plan.Impact, revoked, plan.Organizations.Select(OrganizacionDatos.Administrative).ToArray());
    }
}
