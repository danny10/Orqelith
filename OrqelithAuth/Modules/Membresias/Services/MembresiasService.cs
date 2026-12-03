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
using OrqelithAuth.Modules.Membresias.Repository;
using OrqelithAuth.Modules.Organizaciones.Services;

namespace OrqelithAuth.Modules.Membresias.Services;

public sealed class MembresiasService(MembresiasRepository repository, OrganizacionesService organizations, AccountProvisioningService provisioning, UserManager<Usuario> users, TimeProvider? clock = null) : IMembresiasService
{
    internal static string Perms(string role, string[]? requested, bool global)
    {
        if (role is not (CompanyRoles.AdministradorEmpresa or CompanyRoles.Operador or CompanyRoles.Consulta) || (!global && role != CompanyRoles.Operador))
            throw new BusinessException("Rol no autorizado.");
        var list = requested ?? Array.Empty<string>();
        if (role != CompanyRoles.Operador && list.Length != 0 || list.Any(p => !Permissions.OperatorAllowlist.Contains(p, StringComparer.Ordinal)))
            throw new BusinessException("Permiso no autorizado.");
        return string.Join(',', list.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal));
    }

    public async Task<PagedResponseDto<MiembroItem>> Members(Guid org, MiembrosListRequestDto request, ClaimsPrincipal actor, CancellationToken ct)
    {
        await organizations.Access(org, actor, true, ct);
        return await repository.Members(org, request, ct);
    }

    public async Task<IReadOnlyList<MiembroItem>> GetAsync(Guid org, MiembrosListRequestDto request, ClaimsPrincipal actor, CancellationToken ct)
    {
        await organizations.Access(org, actor, true, ct);
        return (await repository.Members(org, request, ct, paginated: false)).Registros;
    }

    public async Task<AltaMiembroResultadoDto> AddMember(Guid org, AltaMiembroDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        await using var tx = await repository.BeginAsync(ct);
        var entity = await organizations.Access(org, actor, true, ct);
        // Global can prepare a NEW administrator for an inactive organization, without granting access.
        // This is the recovery path for legacy organizations without any eligible administrator.
        if (!entity.Activa && (!Global(actor) || dto.Rol != CompanyRoles.AdministradorEmpresa || dto.Usuario.VincularExistente))
            throw new BusinessException("Organización inactiva. Solo Global puede registrar un administrador nuevo para preparar su reactivación.");
        var permissions = Perms(dto.Rol, dto.Permisos, Global(actor));
        if (!Global(actor) && dto.Usuario.VincularExistente)
            throw new ForbiddenAppException("Usa la asignación autorizada de operadores desde Usuarios.");
        var (user, created) = await provisioning.Provision(dto.Usuario);
        if (!entity.Activa)
            await provisioning.SuspendNewAccount(user, org, actor, trace, "Preparación de reactivación empresarial.");
        if (await repository.ExistsAsync(org, user.Id, ct))
            throw new ConflictException("Ya existe una membresía. Edítala desde el listado.");
        repository.Add(new Membresia
        {
            OrganizacionId = org,
            UsuarioId = user.Id,
            Rol = dto.Rol,
            Permisos = permissions
        });
        Audit(actor, org, "Usuario", user.Id, created ? "USUARIO_CREADO" : "USUARIO_VINCULADO", null, new
        {
            user.Id,
            user.Email,
            user.NombreCompleto,
            PerfilPersonalRegistrado = user.NumeroDocumento != null,
            user.ActivacionAdministrativa,
            user.CambioContrasenaPendiente
        }, trace);
        if (created && user.ActivacionAdministrativa)
            Audit(actor, org, "Usuario", user.Id, "ACTIVACION_ADMINISTRATIVA", null, new
            {
                user.CambioContrasenaPendiente,
                user.EmailConfirmed
            }, trace);
        Audit(actor, org, "Membresia", user.Id, "MEMBRESIA_CREADA", null, new
        {
            Rol = dto.Rol,
            Permisos = permissions,
            Activa = true
        }, trace);
        await Save(ct);
        await Revoke(user.Id, ct);
        await tx.CommitAsync(ct);
        return new AltaMiembroResultadoDto(user.Id, await provisioning.Invite(user, created && dto.Usuario.EnviarInvitacion));
    }

    public async Task ChangeMember(Guid org, Guid userId, CambiarMiembroDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        await using var tx = await repository.BeginAsync(ct);
        await ChangeMemberCore(org, userId, dto, actor, trace, ct);
        await tx.CommitAsync(ct);
    }

    internal async Task ChangeMemberCore(Guid org, Guid userId, CambiarMiembroDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct, string? reason = null)
    {
        var entity = await organizations.Access(org, actor, true, ct);
        if (!entity.Activa)
            throw new BusinessException("Organización inactiva.");
        if (actor.RequiredUserId() == userId)
            throw new BusinessException("No puedes modificar tu propia membresía.");
        var m = await repository.FindAsync(org, userId, ct) ?? throw new NotFoundException("Membresía no encontrada.");
        if (await users.IsInRoleAsync(m.Usuario, CompanyRoles.AdministradorGlobal) || (!Global(actor) && m.Rol != CompanyRoles.Operador))
            throw new ForbiddenAppException("No autorizado para administrar esta cuenta.");
        ConcurrencyVersion.RequireMatch(dto.MembresiaVersion, m.RowVersion);
        var role = dto.Has(nameof(dto.Rol)) ? dto.Rol ?? throw new BusinessException("Rol obligatorio.") : m.Rol;
        var active = dto.Has(nameof(dto.Activa)) ? dto.Activa ?? throw new BusinessException("Estado obligatorio.") : m.Activa;
        var requested = dto.Has(nameof(dto.Permisos)) ? dto.Permisos : m.Permisos.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (m.Rol == CompanyRoles.AdministradorEmpresa && (!active || role != CompanyRoles.AdministradorEmpresa) &&
            !await repository.OtherAdministratorAsync(org, userId, ct))
            throw new ConflictException("No puedes retirar el último administrador de la organización.");
        var permissions = Perms(role, requested, Global(actor));
        // Compare permission sets after validating the requested grants; order/duplicates are not access changes.
        var existingPermissions = m.Permisos.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var requestedPermissions = permissions.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var membershipChanged = m.Rol != role || m.Activa != active ||
            !existingPermissions.ToHashSet(StringComparer.Ordinal).SetEquals(requestedPermissions);
        if (membershipChanged)
        {
            var before = new
            {
                m.Rol,
                m.Permisos,
                m.Activa
            };
            m.Rol = role;
            m.Permisos = permissions;
            m.Activa = active;
            Audit(actor, org, "Membresia", userId, "MEMBRESIA_ACTUALIZADA", before, new
            {
                m.Rol,
                m.Permisos,
                m.Activa
            }, trace, reason);
            await Save(ct);
        }
        var accountChanged = await ReconcileAccountAccessAsync(m, org, userId, actor, trace, reason, ct);
        // Keep existing sessions only when neither membership nor account access changed.
        if (membershipChanged || accountChanged)
            await Revoke(userId, ct);
    }

    private async Task<bool> ReconcileAccountAccessAsync(Membresia m, Guid org, Guid userId,
        ClaimsPrincipal actor, string trace, string? reason, CancellationToken ct)
    {
        // Even on a no-op, reconcile inconsistent account state within the existing transaction.
        var hasAccess = await repository.HasAccessAsync(userId, ct);
        var user = m.Usuario;
        var accountChanged = (!hasAccess && user.Activo) || (hasAccess && !user.Activo && user.SuspendidoPorOrganizacion);
        if (accountChanged)
        {
            var previous = new
            {
                user.Activo,
                user.SuspendidoPorOrganizacion
            };
            user.Activo = hasAccess;
            user.SuspendidoPorOrganizacion = !hasAccess;
            if (!(await users.UpdateAsync(user)).Succeeded)
                throw new ConflictException("No se pudo actualizar el acceso de la cuenta.");
            Audit(actor, org, "Usuario", userId, hasAccess ? "USUARIO_REACTIVADO_POR_MEMBRESIA" : "USUARIO_SUSPENDIDO_POR_MEMBRESIA", previous, new
            {
                user.Activo,
                user.SuspendidoPorOrganizacion
            }, trace, reason);
            await Save(ct);
        }
        return accountChanged;
    }

    public async Task<InvitacionResultadoDto> ResendInvite(Guid org, Guid userId, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        if (!provisioning.MailEnabled)
            throw new ForbiddenAppException("El servicio de correo todavía no está disponible.");
        var entity = await organizations.Access(org, actor, true, ct);
        if (!entity.Activa)
            throw new BusinessException("Organización inactiva.");
        var membership = await repository.FindAsync(org, userId, ct, true)
            ?? throw new NotFoundException("Membresía no encontrada.");
        if ((!Global(actor) && membership.Rol != CompanyRoles.Operador) || !membership.Usuario.Activo || membership.Usuario.EmailConfirmed)
            throw new ForbiddenAppException("No se puede reenviar la invitación para esta cuenta.");
        var sent = await provisioning.Invite(membership.Usuario, true);
        Audit(actor, org, "Usuario", userId, "INVITACION_REENVIADA", null, new
        {
            Enviada = sent
        }, trace);
        await Save(ct);
        return new InvitacionResultadoDto(sent);
    }

    private Task Save(CancellationToken ct) =>
        AdministrativeSave.ExecuteAsync(repository.SaveChangesAsync, ct);

    private void Audit(ClaimsPrincipal actor, Guid? org, string entity, Guid entityId, string action, object? before, object after, string trace, string? motivo = null) =>
        repository.AddAudit(AdministrativeAuditMapper.Create(actor, org, entity, entityId, action, before, after, trace, motivo, clock));

    private Task<int> Revoke(Guid user, CancellationToken ct) => repository.RevokeAsync(user, ct);
}
