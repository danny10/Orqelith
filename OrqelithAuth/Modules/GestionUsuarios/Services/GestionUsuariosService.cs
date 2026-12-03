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
using OrqelithAuth.Modules.GestionUsuarios.Repository;
using OrqelithAuth.Modules.Membresias.Services;
using OrqelithAuth.Modules.Organizaciones.Services;

namespace OrqelithAuth.Modules.GestionUsuarios.Services;

public sealed class GestionUsuariosService(GestionUsuariosRepository repository, OrganizacionesService organizations, MembresiasService membershipsService, AccountProvisioningService provisioning, UserManager<Usuario> users, TimeProvider? clock = null) : IGestionUsuariosService
{
    private async Task<Guid?> UserAdminScope(ClaimsPrincipal actor, CancellationToken ct)
    {
        if (Global(actor))
        {
            GlobalOnly(actor);
            return null;
        }
        var id = Context(actor) ?? throw new ForbiddenAppException("Selecciona una organización.");
        await organizations.Access(id, actor, true, ct);
        return id;
    }

    public async Task<PagedResponseDto<GestionUsuarioItem>> UserList(GestionUsuariosListDto request, ClaimsPrincipal actor, CancellationToken ct) =>
        await repository.UserList(request, await UserAdminScope(actor, ct), actor.RequiredUserId(), ct);
    public async Task<IReadOnlyList<GestionUsuarioItem>> GetAsync(GestionUsuariosListDto request, ClaimsPrincipal actor, CancellationToken ct) =>
        (await repository.UserList(request, await UserAdminScope(actor, ct), actor.RequiredUserId(), ct, paginated: false)).Registros;
    public async Task<PagedResponseDto<DestinoItem>> Destinations(DestinosListDto request, ClaimsPrincipal actor, CancellationToken ct) =>
        await repository.Destinations(request, await UserAdminScope(actor, ct), actor.RequiredUserId(), ct);

    public async Task<IReadOnlyList<DestinoItem>> SearchDestinations(DestinosListDto request, ClaimsPrincipal actor, CancellationToken ct) =>
        (await repository.Destinations(request, await UserAdminScope(actor, ct), actor.RequiredUserId(), ct, paginated: false)).Registros;

    private async Task<(Membresia Member, Organizacion Organization)> Source(MembresiaSeleccionDto item, ClaimsPrincipal actor, CancellationToken ct)
    {
        var organization = await organizations.Access(item.OrganizacionId, actor, true, ct);
        if (item.UsuarioId == actor.RequiredUserId())
            throw new ForbiddenAppException("No puedes modificar tu propia membresía.");
        var member = await repository.FindMemberAsync(item.OrganizacionId, item.UsuarioId, ct) ?? throw new NotFoundException("Membresía no encontrada.");
        RequireManageableMember(member, actor, await users.IsInRoleAsync(member.Usuario, CompanyRoles.AdministradorGlobal));
        return (member, organization);
    }

    private static void RequireManageableMember(Membresia member, ClaimsPrincipal actor, bool globalUser)
    {
        if (member.Usuario.CuentaPersonal || (!Global(actor) && member.Rol != CompanyRoles.Operador) || globalUser)
            throw new ForbiddenAppException("No autorizado para administrar esta cuenta.");
    }

    private async Task<List<(Membresia Member, Organizacion Organization)>> AssignmentSourcesAsync(
        MembresiaSeleccionDto[] selection, ClaimsPrincipal actor, CancellationToken ct)
    {
        // Scope is authorized before reading the members of each source organization.
        var orgs = new Dictionary<Guid, Organizacion>();
        var members = new Dictionary<(Guid, Guid), Membresia>();
        foreach (var group in selection.GroupBy(item => item.OrganizacionId))
        {
            orgs.Add(group.Key, await organizations.Access(group.Key, actor, true, ct));
            if (group.Any(item => item.UsuarioId == actor.RequiredUserId()))
                throw new ForbiddenAppException("No puedes modificar tu propia membresía.");
            var ids = group.Select(item => item.UsuarioId).ToArray();
            foreach (var member in await repository.FindMembersAsync(group.Key, ids, ct))
                members.Add((member.OrganizacionId, member.UsuarioId), member);
        }
        var userIds = selection.Select(item => item.UsuarioId).ToArray();
        var normalizedRole = users.NormalizeName(CompanyRoles.AdministradorGlobal) ?? CompanyRoles.AdministradorGlobal.ToUpperInvariant();
        var globals = (await repository.GlobalUsersAsync(userIds, normalizedRole, ct)).ToHashSet();
        var result = new List<(Membresia, Organizacion)>(selection.Length);
        foreach (var item in selection)
        {
            if (!members.TryGetValue((item.OrganizacionId, item.UsuarioId), out var member))
                throw new NotFoundException("Membresía no encontrada.");
            RequireManageableMember(member, actor, globals.Contains(member.UsuarioId));
            result.Add((member, orgs[item.OrganizacionId]));
        }
        return result;
    }

    private static void ValidateBatch(LoteMembresiasDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Motivo) || dto.Motivo.Length > 500)
            throw new BusinessException("Motivo obligatorio.");
        if (dto.Seleccion is null || dto.Seleccion.Length is < 1 or > 100 || dto.Seleccion.Any(x => x is null) || dto.Seleccion.Select(x => (x.OrganizacionId, x.UsuarioId)).Distinct().Count() != dto.Seleccion.Length || dto.DestinoId.HasValue == dto.Activa.HasValue)
            throw new BusinessException("Selecciona entre 1 y 100 membresías y una única acción.");
        if (dto.DestinoId.HasValue && dto.Seleccion.Select(x => x.UsuarioId).Distinct().Count() != dto.Seleccion.Length)
            throw new BusinessException("Selecciona una sola membresía de origen por usuario.");
    }

    public async Task<ResultadoLoteUsuariosDto> ApplyBatch(LoteMembresiasDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        ValidateBatch(dto);
        await using var tx = await repository.BeginAsync(ct);
        var scope = await UserAdminScope(actor, ct);
        var (processed, omitted) = dto.DestinoId is Guid dest
            ? (await AssignMembershipsAsync(dto, actor, trace, scope, dest, ct), 0)
            : await ApplyMembershipStateAsync(dto, actor, trace, ct);
        await tx.CommitAsync(ct);
        return new(processed, omitted);
    }

    private async Task<int> AssignMembershipsAsync(LoteMembresiasDto dto, ClaimsPrincipal actor, string trace,
        Guid? scope, Guid dest, CancellationToken ct)
    {
        var target = await repository.FindDestinationAsync(dest, ct) ?? throw new NotFoundException("Organización de destino no disponible.");
        if (scope.HasValue && !await repository.IsDestinationAdminAsync(dest, actor.RequiredUserId(), ct))
            throw new ForbiddenAppException("No autorizado en la organización de destino.");
        var userIds = dto.Seleccion.Select(item => item.UsuarioId).ToArray();
        var sources = await AssignmentSourcesAsync(dto.Seleccion, actor, ct);
        var existing = (await repository.ExistingDestinationUsersAsync(dest, userIds, ct)).ToHashSet();
        var validated = new List<(MembresiaSeleccionDto Item, Membresia Source, string Permissions)>(sources.Count);
        for (var i = 0; i < sources.Count; i++)
        {
            var item = dto.Seleccion[i];
            var (source, organization) = sources[i];
            ConcurrencyVersion.RequireMatch(item.MembresiaVersion, source.RowVersion);
            if (!source.Activa || !source.Usuario.Activo || !source.Usuario.AccesoHabilitado || !organization.Activa)
                throw new BusinessException("Solo se asignan cuentas habilitadas, activas y con membresía activa.");
            if (existing.Contains(item.UsuarioId))
                throw new ConflictException("Una cuenta ya tiene membresía en el destino. Edítala desde el listado.");
            var perms = MembresiasService.Perms(source.Rol, source.Permisos.Split(',', StringSplitOptions.RemoveEmptyEntries), Global(actor));
            validated.Add((item, source, perms));
        }
        // Do not track or persist any insert before the entire batch has been validated.
        foreach (var (item, source, perms) in validated)
        {
            repository.AddMember(new Membresia
            {
                OrganizacionId = target.Id,
                UsuarioId = item.UsuarioId,
                Rol = source.Rol,
                Permisos = perms,
                Activa = true
            });
            Audit(actor, target.Id, "Membresia", item.UsuarioId, "MEMBRESIA_ASIGNADA", null, new
            {
                source.Rol,
                Permisos = perms,
                Activa = true,
                Origen = item.OrganizacionId
            }, trace, dto.Motivo.Trim());
        }
        await Save(ct);
        await repository.RevokeBatchAsync(userIds, ct);
        return validated.Count;
    }

    private async Task<(int Processed, int Omitted)> ApplyMembershipStateAsync(
        LoteMembresiasDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        var active = dto.Activa!.Value;
        var sources = await AssignmentSourcesAsync(dto.Seleccion, actor, ct);
        var changes = new List<(Membresia Member, string Permissions)>();
        for (var i = 0; i < sources.Count; i++)
        {
            var (member, organization) = sources[i];
            ConcurrencyVersion.RequireMatch(dto.Seleccion[i].MembresiaVersion, member.RowVersion);
            if (!organization.Activa)
                throw new BusinessException("Organización inactiva.");
            if (member.Activa == active)
                continue;
            var permissions = MembresiasService.Perms(member.Rol,
                member.Permisos.Split(',', StringSplitOptions.RemoveEmptyEntries), Global(actor));
            changes.Add((member, permissions));
        }
        if (changes.Count == 0)
            return (0, sources.Count);

        if (!active)
            await RequireRemainingAdministratorsAsync(changes, ct);

        var reason = dto.Motivo.Trim();
        foreach (var (member, permissions) in changes)
        {
            var before = new
            {
                member.Rol,
                member.Permisos,
                member.Activa
            };
            member.Activa = active;
            member.Permisos = permissions;
            Audit(actor, member.OrganizacionId, "Membresia", member.UsuarioId, "MEMBRESIA_ACTUALIZADA",
                before, new
                {
                    member.Rol,
                    member.Permisos,
                    member.Activa
                }, trace, reason);
        }
        await Save(ct);

        await ReconcileMembershipAccountsAsync(changes, actor, trace, reason, ct);
        return (changes.Count, sources.Count - changes.Count);
    }

    private async Task RequireRemainingAdministratorsAsync(List<(Membresia Member, string Permissions)> changes,
        CancellationToken ct)
    {
        var removed = changes.Where(x => x.Member.Rol == CompanyRoles.AdministradorEmpresa)
            .Select(x => (x.Member.OrganizacionId, x.Member.UsuarioId)).ToHashSet();
        if (removed.Count > 0)
        {
            var affected = removed.Select(x => x.OrganizacionId).Distinct().ToArray();
            var administrators = await repository.ActiveAdministratorsAsync(affected, ct);
            var remaining = administrators.Where(x => !removed.Contains((x.OrganizationId, x.UserId)))
                .Select(x => x.OrganizationId).ToHashSet();
            if (affected.Any(org => !remaining.Contains(org)))
                throw new ConflictException("No puedes retirar el último administrador de la organización.");
        }
    }

    private async Task ReconcileMembershipAccountsAsync(List<(Membresia Member, string Permissions)> changes,
        ClaimsPrincipal actor, string trace, string reason, CancellationToken ct)
    {
        // Reconcile each identity once against the final membership state, not intermediate rows.
        var byUser = changes.GroupBy(x => x.Member.UsuarioId).ToArray();
        var ids = byUser.Select(x => x.Key).ToArray();
        var access = (await repository.UsersWithActiveMembershipsAsync(ids, ct)).ToHashSet();
        foreach (var group in byUser)
        {
            var member = group.Last().Member;
            var user = member.Usuario;
            var hasAccess = access.Contains(user.Id);
            if (!((!hasAccess && user.Activo) || (hasAccess && !user.Activo && user.SuspendidoPorOrganizacion)))
                continue;
            var before = new
            {
                user.Activo,
                user.SuspendidoPorOrganizacion
            };
            user.Activo = hasAccess;
            user.SuspendidoPorOrganizacion = !hasAccess;
            if (!(await users.UpdateAsync(user)).Succeeded)
                throw new ConflictException("No se pudo actualizar el acceso de la cuenta.");
            Audit(actor, member.OrganizacionId, "Usuario", user.Id,
                hasAccess ? "USUARIO_REACTIVADO_POR_MEMBRESIA" : "USUARIO_SUSPENDIDO_POR_MEMBRESIA",
                before, new
                {
                    user.Activo,
                    user.SuspendidoPorOrganizacion
                }, trace, reason);
        }
        await Save(ct);
        await repository.RevokeBatchAsync(ids, ct);
    }

    public async Task EditAccess(Guid org, Guid id, EditarAccesoDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        await using var tx = await repository.BeginAsync(ct);
        await UserAdminScope(actor, ct);
        var (member, _) = await Source(new(org, id), actor, ct);
        ConcurrencyVersion.RequireMatch(dto.Cambios.MembresiaVersion, member.RowVersion);
        if (member.Rol != dto.RolAnterior || member.Permisos != dto.PermisosAnteriores || member.Activa != dto.ActivaAnterior)
            throw new ConflictException("La membresía cambió. Actualiza el listado.");
        await membershipsService.ChangeMemberCore(org, id, dto.Cambios, actor, trace, ct);
        await tx.CommitAsync(ct);
    }

    private static object AccountSnapshot(Usuario user) => new
    {
        user.NombreCompleto,
        user.Email,
        user.PhoneNumber,
        user.Activo,
        user.SuspendidoPorOrganizacion
    };

    public async Task EditAccount(Guid org, Guid id, EditarCuentaDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        await using var tx = await repository.BeginAsync(ct);
        var scope = await UserAdminScope(actor, ct);
        var (member, _) = await Source(new(org, id), actor, ct);
        var user = member.Usuario;
        if (scope.HasValue)
        {
            var actorId = actor.RequiredUserId();
            if (await repository.OutsideAdministrationAsync(id, actorId, ct))
                throw new ForbiddenAppException("La identidad pertenece a organizaciones fuera de tu administración; solo Global puede editarla.");
        }
        if (dto.Has(nameof(dto.NombreCompleto)) && (string.IsNullOrWhiteSpace(dto.NombreCompleto) || dto.NombreCompleto.Trim().Length > 180))
            throw new BusinessException("Nombre obligatorio.");
        if (string.IsNullOrWhiteSpace(dto.Version))
            throw new BusinessException("Versión de cuenta obligatoria.");
        if (dto.Version != user.ConcurrencyStamp)
            throw new ConflictException("La cuenta fue modificada. Actualiza el listado.");
        var before = AccountSnapshot(user);
        var personalBefore = DatosPersonales.Read(user);
        if (dto.DatosPersonales is { } personal)
        {
            DatosPersonales.Validate(personal, clock);
            await provisioning.UniqueDocument(personal, id, ct);
            DatosPersonales.Apply(user, personal, clock);
        }
        else if (dto.Has(nameof(dto.NombreCompleto)))
        {
            if (user.NumeroDocumento is not null)
                throw new BusinessException("Completa los datos personales para modificar el nombre de esta cuenta.");
            user.NombreCompleto = dto.NombreCompleto!.Trim();
        }
        var phone = dto.DatosPersonales is not null || !dto.Has(nameof(dto.Telefono)) ? user.PhoneNumber : string.IsNullOrWhiteSpace(dto.Telefono) ? null : dto.Telefono.Trim();
        if (user.PhoneNumber != phone)
        {
            user.PhoneNumber = phone;
            user.PhoneNumberConfirmed = false;
        }
        IdentityResult result;
        try
        {
            result = await users.UpdateAsync(user);
        }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException sql && SqlServerErrorCodes.IsUniqueViolation(sql.Number))
        {
            throw new ConflictException("Ya existe una cuenta con ese documento.");
        }
        if (!result.Succeeded)
            throw new ConflictException("No se pudo actualizar la cuenta.");
        var personalAfter = DatosPersonales.Read(user);
        var changed = typeof(DatosPersonalesDto).GetProperties().Where(p => !Equals(p.GetValue(personalBefore), p.GetValue(personalAfter))).Select(p => p.Name).ToArray();
        foreach (var orgId in await repository.OrganizationIdsAsync(id, ct))
            Audit(actor, orgId, "Usuario", id, "USUARIO_ACTUALIZADO", before, new
            {
                user.NombreCompleto,
                user.Email,
                user.PhoneNumber,
                user.Activo,
                CamposPersonalesModificados = changed
            }, trace);
        await Save(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<ResultadoLoteUsuariosDto> AccountState(EstadoCuentasDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        GlobalOnly(actor);
        if (string.IsNullOrWhiteSpace(dto.Motivo) || dto.Motivo.Length > 500)
            throw new BusinessException("Motivo obligatorio.");
        if (dto.Usuarios is null || dto.Usuarios.Length is < 1 or > 100 || dto.Usuarios.Distinct().Count() != dto.Usuarios.Length)
            throw new BusinessException("Selección inválida.");
        if (dto.Versiones is null || dto.Versiones.Count != dto.Usuarios.Length ||
            dto.Usuarios.Any(id => !dto.Versiones.TryGetValue(id, out var version) || string.IsNullOrWhiteSpace(version)))
            throw new BusinessException("Cada cuenta seleccionada requiere su versión.");
        await using var tx = await repository.BeginAsync(ct);
        var accounts = (await repository.FindAccountsAsync(dto.Usuarios, ct)).ToDictionary(u => u.Id);
        var membershipsByUser = (await repository.AccountMembershipsAsync(dto.Usuarios, ct)).ToLookup(m => m.UsuarioId);
        var normalizedRole = users.NormalizeName(CompanyRoles.AdministradorGlobal) ?? CompanyRoles.AdministradorGlobal.ToUpperInvariant();
        var globals = (await repository.GlobalUsersAsync(dto.Usuarios, normalizedRole, ct)).ToHashSet();
        var (planned, omitted) = PlanAccountState(dto, actor, accounts, membershipsByUser, globals);
        var changedIds = planned.Select(item => item.User.Id).ToArray();
        if (!dto.Activo && changedIds.Length > 0)
        {
            var affectedOrganizations = changedIds.SelectMany(id => membershipsByUser[id])
                .Where(m => m.Activa && m.Organizacion.Activa && m.Rol == CompanyRoles.AdministradorEmpresa)
                .Select(m => m.OrganizacionId).Distinct().ToArray();
            if (affectedOrganizations.Length > 0)
            {
                // Evaluate the final state of the entire batch, not each administrator in isolation.
                var withRemainingAdmin = (await repository.OrganizationsWithOtherAdministratorsAsync(affectedOrganizations, changedIds, ct)).ToHashSet();
                if (affectedOrganizations.Any(org => !withRemainingAdmin.Contains(org)))
                    throw new ConflictException("No puedes desactivar al último administrador de una empresa activa.");
            }
        }
        var auditRows = new List<AuditEvent>();
        foreach (var (user, active, suspended) in planned)
        {
            var before = AccountSnapshot(user);
            user.Activo = active;
            user.SuspendidoPorOrganizacion = suspended;
            // Identity owns concurrency stamps and user validation; do not bypass UpdateAsync.
            if (!(await users.UpdateAsync(user)).Succeeded)
                throw new ConflictException("La cuenta fue modificada.");
            foreach (var m in membershipsByUser[user.Id])
                auditRows.Add(AdministrativeAuditMapper.Create(actor, m.OrganizacionId, "Usuario", user.Id,
                    dto.Activo ? (user.Activo ? "USUARIO_REACTIVADO" : "USUARIO_HABILITADO_PENDIENTE_ORGANIZACION") : "USUARIO_DESACTIVADO",
                    before, AccountSnapshot(user), trace, dto.Motivo.Trim(), clock));
        }
        if (changedIds.Length > 0)
        {
            foreach (var audit in auditRows)
                repository.AddAudit(audit);
            await Save(ct);
            await repository.RevokeBatchAsync(changedIds, ct);
        }
        var processed = changedIds.Length;
        await tx.CommitAsync(ct);
        return new(processed, omitted);
    }

    private static (List<(Usuario User, bool Active, bool Suspended)> Planned, int Omitted) PlanAccountState(
        EstadoCuentasDto dto, ClaimsPrincipal actor, Dictionary<Guid, Usuario> accounts,
        ILookup<Guid, Membresia> membershipsByUser, HashSet<Guid> globals)
    {
        var planned = new List<(Usuario User, bool Active, bool Suspended)>();
        var omitted = 0;
        foreach (var id in dto.Usuarios)
        {
            if (!accounts.TryGetValue(id, out var user))
                throw new NotFoundException("Cuenta no encontrada.");
            if (id == actor.RequiredUserId() || globals.Contains(id))
                throw new ForbiddenAppException("Cuenta no administrable desde esta vista.");
            if (dto.Versiones[id] != user.ConcurrencyStamp)
                throw new ConflictException(ConcurrencyVersion.ConflictMessage);
            var memberships = membershipsByUser[id];
            if (!memberships.Any())
                throw new ConflictException("La cuenta no tiene organización.");
            if (dto.Activo && !memberships.Any(m => m.Activa))
                throw new ConflictException("La cuenta necesita una membresía habilitada.");
            var hasActiveOrganization = memberships.Any(m => m.Activa && m.Organizacion.Activa);
            var nextActive = dto.Activo && hasActiveOrganization;
            var nextSuspended = dto.Activo && !hasActiveOrganization;
            if (user.Activo == nextActive && user.SuspendidoPorOrganizacion == nextSuspended)
            {
                omitted++;
                continue;
            }
            planned.Add((user, nextActive, nextSuspended));
        }
        return (planned, omitted);
    }

    private Task Save(CancellationToken ct) =>
        AdministrativeSave.ExecuteAsync(repository.SaveChangesAsync, ct);

    private void Audit(ClaimsPrincipal actor, Guid? org, string entity, Guid entityId, string action, object? before, object after, string trace, string? motivo = null) =>
        repository.AddAudit(AdministrativeAuditMapper.Create(actor, org, entity, entityId, action, before, after, trace, motivo, clock));

    private Task<int> Revoke(Guid user, CancellationToken ct) => repository.RevokeAsync(user, ct);
}
