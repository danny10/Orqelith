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
using OrqelithAuth.Modules.Personal.Repository;

namespace OrqelithAuth.Modules.Personal.Services;

public sealed class CuentasPersonalesService(CuentasPersonalesRepository repository, AccountProvisioningService provisioning, UserManager<Usuario> users, TimeProvider? clock = null) : ICuentasPersonalesService
{
    private static void PersonalAdmin(ClaimsPrincipal actor)
    {
        GlobalOnly(actor);
        if (Context(actor).HasValue)
            throw new ForbiddenAppException("Sal de la organización para administrar cuentas personales.");
    }

    private static string PersonalReason(string? value)
    {
        var reason = value?.Trim();
        if (reason is null || reason.Length is < 5 or > 500 || reason.Any(char.IsControl))
            throw new BusinessException("Indica un motivo válido de 5 a 500 caracteres.");
        return reason;
    }

    public Task<PagedResponseDto<CuentaPersonalItem>> PersonalAccounts(PersonalAccountsListDto request, ClaimsPrincipal actor, CancellationToken ct)
    {
        PersonalAdmin(actor);
        return repository.PersonalAccounts(request, ct);
    }

    public async Task<IReadOnlyList<CuentaPersonalItem>> GetAsync(PersonalAccountsListDto request, ClaimsPrincipal actor, CancellationToken ct)
    {
        PersonalAdmin(actor);
        return (await repository.PersonalAccounts(request, ct, paginated: false)).Registros;
    }

    public async Task<CuentaPersonalItem> CreatePersonalAccount(AltaCuentaPersonalDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        PersonalAdmin(actor);
        var reason = PersonalReason(dto.Motivo);
        // Only the existing administrative activation path is supported; no public self-registration or conversion.
        if (dto.Usuario is null || dto.Usuario.VincularExistente || dto.Usuario.EnviarInvitacion || string.IsNullOrWhiteSpace(dto.Usuario.Email) || string.IsNullOrWhiteSpace(dto.Usuario.Password))
            throw new BusinessException("Registra una cuenta nueva con contraseña inicial y activación administrativa.");
        await using var tx = await repository.BeginAsync(ct);
        await repository.LockAsync( users.NormalizeEmail(dto.Usuario.Email.Trim()) ?? dto.Usuario.Email.Trim().ToUpperInvariant());
        var (user, created) = await provisioning.Provision(dto.Usuario);
        if (!created)
            throw new ConflictException("No se permite convertir una cuenta existente.");
        user.CuentaPersonal = true;
        if (!(await users.UpdateAsync(user)).Succeeded)
            throw new ConflictException("No se pudo habilitar la cuenta personal.");
        Audit(actor, null, "CuentaPersonal", user.Id, "CUENTA_PERSONAL_CREADA", null, new
        {
            user.CuentaPersonal,
            user.Activo,
            user.CambioContrasenaPendiente
        }, trace, reason);
        await Save(ct);
        await tx.CommitAsync(ct);
        return PersonalItem(user);
    }

    public async Task<CuentaPersonalItem> ChangePersonalAccount(Guid id, EstadoCuentaPersonalDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        PersonalAdmin(actor);
        var reason = PersonalReason(dto.Motivo);
        await using var tx = await repository.BeginAsync(ct);
        var user = await repository.FindAsync(id, ct) ?? throw new NotFoundException("Cuenta personal no encontrada.");
        if (user.SuspendidoPorOrganizacion || await repository.HasCompanyContextAsync(id, ct))
            throw new ConflictException("La cuenta presenta un contexto incompatible; requiere revisión.");
        if (string.IsNullOrWhiteSpace(dto.Version) || dto.Version != user.ConcurrencyStamp)
            throw new ConflictException("La cuenta cambió. Actualiza el listado.");
        if (!dto.Activo.HasValue)
            throw new BusinessException("Indica el estado de la cuenta.");
        if (user.Activo == dto.Activo.Value)
        {
            await tx.CommitAsync(ct);
            return PersonalItem(user);
        }
        var before = new
        {
            user.Activo
        };
        user.Activo = dto.Activo.Value;
        if (!(await users.UpdateAsync(user)).Succeeded)
            throw new ConflictException("No se pudo actualizar la cuenta personal.");
        Audit(actor, null, "CuentaPersonal", id, dto.Activo.Value ? "CUENTA_PERSONAL_REACTIVADA" : "CUENTA_PERSONAL_DESACTIVADA", before, new
        {
            user.Activo
        }, trace, reason);
        await Save(ct);
        await Revoke(id, ct);
        await tx.CommitAsync(ct);
        return PersonalItem(user);
    }

    private static CuentaPersonalItem PersonalItem(Usuario u) => new(u.Id, u.NombreCompleto, u.Email, u.Activo, u.CambioContrasenaPendiente, u.ConcurrencyStamp);

    private Task Save(CancellationToken ct) =>
        AdministrativeSave.ExecuteAsync(repository.SaveChangesAsync, ct);

    private void Audit(ClaimsPrincipal actor, Guid? org, string entity, Guid entityId, string action, object? before, object after, string trace, string? motivo = null) =>
        repository.AddAudit(AdministrativeAuditMapper.Create(actor, org, entity, entityId, action, before, after, trace, motivo, clock));

    private Task<int> Revoke(Guid user, CancellationToken ct) => repository.RevokeAsync(user, ct);
}
