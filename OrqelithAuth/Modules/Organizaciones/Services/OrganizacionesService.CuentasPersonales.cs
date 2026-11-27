using System;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Personal.Dto;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Organizaciones.Services;

public sealed partial class OrganizacionesService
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
    public async Task<PagedResponseDto<CuentaPersonalItem>> PersonalAccounts(int pagina, int tamanoPagina, string? busqueda, ClaimsPrincipal actor, CancellationToken ct)
    {
        PersonalAdmin(actor);
        PageBounds.Validate(pagina, tamanoPagina);
        var search = busqueda?.Trim();
        if (search?.Length > 256)
            throw new BusinessException("Búsqueda demasiado extensa.");
        var query = db.Users.AsNoTracking().Where(u => u.CuentaPersonal);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(u => u.NombreCompleto.Contains(search) || (u.Email != null && u.Email.Contains(search)));
        var total = await query.CountAsync(ct);
        var list = await query.OrderBy(u => u.NombreCompleto).ThenBy(u => u.Id).Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina)
            .Select(u => new CuentaPersonalItem(u.Id, u.NombreCompleto, u.Email, u.Activo, u.CambioContrasenaPendiente, u.ConcurrencyStamp)).ToListAsync(ct);
        return PagedResponseDto<CuentaPersonalItem>.Create(pagina, tamanoPagina, total, list);
    }
    public async Task<CuentaPersonalItem> CreatePersonalAccount(AltaCuentaPersonalDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct)
    {
        PersonalAdmin(actor);
        var reason = PersonalReason(dto.Motivo);
        // Only the existing administrative activation path is supported; no public self-registration or conversion.
        if (dto.Usuario is null || dto.Usuario.VincularExistente || dto.Usuario.EnviarInvitacion || string.IsNullOrWhiteSpace(dto.Usuario.Email) || string.IsNullOrWhiteSpace(dto.Usuario.Password))
            throw new BusinessException("Registra una cuenta nueva con contraseña inicial y activación administrativa.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await AccountSecurityLock.AcquireAsync(db, users.NormalizeEmail(dto.Usuario.Email.Trim()) ?? dto.Usuario.Email.Trim().ToUpperInvariant());
        var (user, created) = await Provision(dto.Usuario);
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
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id && u.CuentaPersonal, ct) ?? throw new NotFoundException("Cuenta personal no encontrada.");
        if (user.SuspendidoPorOrganizacion || await db.Membresias.AnyAsync(m => m.UsuarioId == id, ct) || await db.UserRoles.AnyAsync(r => r.UserId == id, ct))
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
}
