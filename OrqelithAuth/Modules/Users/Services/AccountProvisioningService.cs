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
using OrqelithAuth.Modules.Users.Repository;
using OrqelithAuth.Modules.Auditoria.Mapper;

namespace OrqelithAuth.Modules.Users.Services;

public sealed class AccountProvisioningService(UserManager<Usuario> users, AccountProvisioningRepository repository, ISecurityEmailDelivery mail, IConfiguration configuration, ILogger<AccountProvisioningService> logger, TimeProvider? clock = null)
{
    internal bool MailEnabled => configuration.GetValue("Mail:SecurityFlowsEnabled", false);
    internal async Task<(Usuario User, bool Created)> Provision(AltaUsuarioOrganizacionDto dto)
    {
        var validation = new System.Collections.Generic.List<System.ComponentModel.DataAnnotations.ValidationResult>();
        if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(dto, new System.ComponentModel.DataAnnotations.ValidationContext(dto), validation, true))
            throw new BusinessException(string.Join(" | ", validation.Select(x => x.ErrorMessage)));
        var email = dto.Email.Trim();
        var existing = await users.FindByEmailAsync(email);
        if (existing != null)
        {
            if (!dto.VincularExistente)
                throw new ConflictException("El correo ya existe. Confirma explícitamente la vinculación de la cuenta existente.");
            if (existing.CuentaPersonal || !existing.Activo || !existing.AccesoHabilitado || await users.IsInRoleAsync(existing, CompanyRoles.AdministradorGlobal))
                throw new BusinessException("No se puede vincular esta cuenta.");
            if (!await repository.HasMembershipAsync(existing.Id))
                throw new BusinessException("La cuenta no tiene una membresía empresarial existente.");
            return (existing, false);
        }
        if (dto.VincularExistente)
            throw new NotFoundException("La cuenta indicada no existe.");
        if (dto.DatosPersonales is not { } personal)
            throw new BusinessException("Datos personales obligatorios.");
        DatosPersonales.Validate(personal, clock);
        await UniqueDocument(personal, null, CancellationToken.None);
        if (dto.EnviarInvitacion && !MailEnabled)
            throw new BusinessException("La activación por correo todavía no está disponible. Selecciona activación administrativa.");
        if (dto.Password is null && !dto.EnviarInvitacion)
            throw new BusinessException("Selecciona invitación o proporciona una contraseña.");
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            FechaCreacionUtc = (clock ?? TimeProvider.System).GetUtcNow(),
            Email = email,
            UserName = email,
            NombreCompleto = personal.FullName(),
            Activo = true,
            LockoutEnabled = true,
            ActivacionAdministrativa = !dto.EnviarInvitacion,
            CambioContrasenaPendiente = dto.Password is not null
        };
        DatosPersonales.Apply(user, personal, clock);
        IdentityResult created;
        try
        {
            created = dto.Password is null ? await users.CreateAsync(user) : await users.CreateAsync(user, dto.Password);
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException sql && SqlServerErrorCodes.IsUniqueViolation(sql.Number))
        {
            throw new ConflictException("Ya existe una cuenta con ese correo o documento.");
        }
        if (!created.Succeeded)
            throw new BusinessException(string.Join(" | ", created.Errors.Select(e => e.Description)));
        // Roles operativos se obtienen de la membresía, jamás se otorgan globalmente.
        return (user, true);
    }

    internal async Task UniqueDocument(DatosPersonalesDto dto, Guid? id, CancellationToken ct)
    {
        var number = DatosPersonalesDto.NormalizeDocument(dto.NumeroDocumento);
        if (await repository.DocumentExistsAsync(dto, id, number, ct))
            throw new ConflictException("Ya existe una cuenta con ese documento.");
    }

    internal async Task<bool?> Invite(Usuario user, bool send)
    {
        if (!send)
            return null;
        if (!MailEnabled)
            return false;
        try
        {
            var confirmation = await users.GenerateEmailConfirmationTokenAsync(user);
            var reset = await users.GeneratePasswordResetTokenAsync(user);
            await mail.SendAsync(user.Email!, "Invitación a Orqelith", $"UsuarioId: {user.Id}\nConfirma tu correo usando el código: {confirmation}\nEstablece tu contraseña con el código de recuperación: {reset}\nEl código de confirmación vence en 24 horas; el de contraseña, en 30 minutos. No compartas estos códigos.");
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning("Invitación no entregada; cuenta persistida. Tipo {ExceptionType}", ex.GetType().Name);
            return false;
        }
    }

    internal async Task SuspendNewAccount(Usuario user, Guid orgId, ClaimsPrincipal actor, string trace, string reason)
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
        repository.AddAudit(AdministrativeAuditMapper.Create(actor, orgId, "Usuario", user.Id, "USUARIO_SUSPENDIDO_POR_ORGANIZACION", before, new
        {
            user.Activo,
            user.SuspendidoPorOrganizacion
        }, trace, reason, clock));
    }
}
