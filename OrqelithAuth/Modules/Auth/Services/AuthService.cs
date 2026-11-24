using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using OrqelithAuth.Core;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Modules.Organizaciones.Entities;
using OrqelithCommon.Security;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Auth.Repository;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Users.Repository;
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Auth.Services;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<Usuario> _users;
    private readonly IUsuarioRepository _repository;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly JwtFunctions _jwt;
    private readonly AuthDbContext? _db;

    public AuthService(UserManager<Usuario> users, IUsuarioRepository repository,
        IRefreshTokenRepository refreshTokens, JwtFunctions jwt, AuthDbContext? db = null)
    {
        _users = users;
        _repository = repository;
        _refreshTokens = refreshTokens;
        _jwt = jwt;
        _db = db;
    }

    public async Task<UsuarioDto> RegisterAsync(RegisterDto dto)
    {
        var email = dto.Email.Trim();
        if (await _repository.FindByEmailAsync(email) is not null)
            throw new ConflictException("El correo ya está registrado.");
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            NombreCompleto = dto.NombreCompleto.Trim(),
            Activo = true,
            LockoutEnabled = true
        };
        var created = await _users.CreateAsync(user, dto.Password);
        if (!created.Succeeded)
            throw new BusinessException(string.Join(" | ", created.Errors.Select(x => x.Description)));
        var assigned = await _users.AddToRoleAsync(user, OrqelithCommon.Constants.Roles.Operador);
        if (!assigned.Succeeded)
        {
            await _users.DeleteAsync(user);
            throw new BusinessException("No se pudo asignar el rol inicial.");
        }
        return new UsuarioDto(user.Id, user.NombreCompleto, email, user.Activo, new[] { OrqelithCommon.Constants.Roles.Operador });
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _repository.FindByEmailAsync(dto.Email.Trim());
        if (user is null || !user.Activo)
            throw new UnauthorizedAppException("Credenciales inválidas.");
        if (_users.SupportsUserLockout && await _users.IsLockedOutAsync(user))
            throw new UnauthorizedAppException("Cuenta temporalmente bloqueada. Intente más tarde.");

        if (!await _users.CheckPasswordAsync(user, dto.Password))
        {
            if (_users.SupportsUserLockout)
            {
                var failed = await _users.AccessFailedAsync(user);
                if (!failed.Succeeded) throw new BusinessException("No fue posible actualizar el bloqueo de la cuenta.");
            }
            throw new UnauthorizedAppException("Credenciales inválidas.");
        }
        DateTimeOffset? mfaVerifiedUtc = null;
        if (user.TwoFactorEnabled)
        {
            if (string.IsNullOrWhiteSpace(dto.CodigoMfa) ||
                !await _users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, dto.CodigoMfa))
            {
                if (_users.SupportsUserLockout)
                    await _users.AccessFailedAsync(user);
                throw new UnauthorizedAppException("Credenciales o segundo factor inválidos.");
            }
            mfaVerifiedUtc = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }
        if (_users.SupportsUserLockout && await _users.GetAccessFailedCountAsync(user) > 0)
        {
            var reset = await _users.ResetAccessFailedCountAsync(user);
            if (!reset.Succeeded) throw new BusinessException("No fue posible restablecer los intentos de acceso.");
        }
        return await IssueTokensAsync(user, null, mfaVerifiedUtc);
    }

    private static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan SessionLimit = TimeSpan.FromHours(8);

    private static bool IsCurrentSession(RefreshToken session, DateTimeOffset now) =>
        session.SesionId.HasValue && session.RevocadoUtc is null &&
        session.InicioSesionUtc.HasValue && session.UltimaActividadUtc.HasValue &&
        session.InicioSesionUtc.Value <= now && session.InicioSesionUtc.Value > now - SessionLimit &&
        session.UltimaActividadUtc.Value <= now && session.UltimaActividadUtc.Value > now - IdleLimit &&
        session.ExpiraUtc > now;

    public async Task<AuthResponseDto> RefreshAsync(RefreshTokenDto dto)
    {
        var existing = await _refreshTokens.FindByHashAsync(JwtFunctions.Hash(dto.RefreshToken));
        var now = DateTimeOffset.UtcNow;
        if (existing is null || !IsCurrentSession(existing, now) || !existing.Usuario.Activo ||
            (_users.SupportsUserLockout && await _users.IsLockedOutAsync(existing.Usuario)) ||
            existing.Usuario.TwoFactorEnabled != existing.MfaVerificadaUtc.HasValue)
            throw new UnauthorizedAppException("Refresh token inválido o vencido.");

        var accessContext = await GetContextAsync(existing.Usuario, existing.OrganizacionId);
        if (accessContext.Organization != existing.OrganizacionId || accessContext.Roles.Length == 0)
            throw new UnauthorizedAppException("La membresía fue revocada o la sesión perdió autorización.");
        var refresh = JwtFunctions.NewRefreshToken();
        var replacement = new RefreshToken
        {
            UsuarioId = existing.UsuarioId,
            SesionId = existing.SesionId,
            OrganizacionId = existing.OrganizacionId,
            MfaVerificadaUtc = existing.MfaVerificadaUtc,
            InicioSesionUtc = existing.InicioSesionUtc,
            UltimaActividadUtc = existing.UltimaActividadUtc, // refresh NO cuenta como actividad.
            TokenHash = JwtFunctions.Hash(refresh),
            ExpiraUtc = existing.InicioSesionUtc!.Value.Add(SessionLimit)
        };
        if (!await _refreshTokens.TryRotateAsync(existing.Id, replacement))
            throw new UnauthorizedAppException("Refresh token inválido o vencido.");
        var access = _jwt.CreateAccessToken(existing.Usuario, accessContext.Roles, existing.SesionId!.Value,
            accessContext.Organization, accessContext.Permissions,
            existing.MfaVerificadaUtc, existing.InicioSesionUtc.Value.Add(SessionLimit));
        return new AuthResponseDto(existing.Usuario.Id, existing.Usuario.Email ?? string.Empty,
            access.Token, access.ExpiresAtUtc, refresh, accessContext.Roles);
    }

    // Crea una unica sesión lógica al completar el login.
    private async Task<AuthResponseDto> IssueTokensAsync(Usuario user, Guid? orgId = null,
        DateTimeOffset? mfaUtc = null)
    {
        var ctx = await GetContextAsync(user, orgId);
        var now = DateTimeOffset.UtcNow;
        var sessionEnd = now.Add(SessionLimit);
        var sesionId = Guid.NewGuid();
        var access = _jwt.CreateAccessToken(user, ctx.Roles, sesionId,
            ctx.Organization, ctx.Permissions, mfaUtc, sessionEnd);
        var refresh = JwtFunctions.NewRefreshToken();
        await _refreshTokens.AddAsync(new RefreshToken
        {
            UsuarioId = user.Id,
            SesionId = sesionId,
            OrganizacionId = ctx.Organization,
            MfaVerificadaUtc = mfaUtc,
            InicioSesionUtc = now,
            UltimaActividadUtc = now,
            FechaCreacionUtc = now,
            TokenHash = JwtFunctions.Hash(refresh),
            ExpiraUtc = sessionEnd
        });
        await _refreshTokens.SaveChangesAsync();
        return new AuthResponseDto(user.Id, user.Email ?? string.Empty,
            access.Token, access.ExpiresAtUtc, refresh, ctx.Roles);
    }

    private async Task<(string[] Roles, Guid? Organization, string[] Permissions)> GetContextAsync(
        Usuario user, Guid? selectedOrgId)
    {
        var identityRoles = await _users.GetRolesAsync(user);
        var global = identityRoles.Contains(global::OrqelithCommon.Constants.Roles.AdministradorGlobal, StringComparer.Ordinal);
        if (_db is null) // Solo compatibilidad con tests unitarios que no utilizan DB.
            return (identityRoles.ToArray(), selectedOrgId, Array.Empty<string>());
        if (global)
        {
            if (selectedOrgId is Guid org && !await _db.Organizaciones.AnyAsync(o => o.Id == org && o.Activa))
                throw new UnauthorizedAppException("Organización no disponible.");
            return (new[] { global::OrqelithCommon.Constants.Roles.AdministradorGlobal }, selectedOrgId, Permissions.GlobalPermissions);
        }
        if (!user.EmailConfirmed)
            return (Array.Empty<string>(), null, Array.Empty<string>());
        var memberships = await _db.Membresias.AsNoTracking().Include(m => m.Organizacion)
            .Where(m => m.UsuarioId == user.Id && m.Activa && m.Organizacion.Activa)
            .ToListAsync();
        var membership = selectedOrgId.HasValue
            ? memberships.SingleOrDefault(x => x.OrganizacionId == selectedOrgId)
            : memberships.Count == 1 ? memberships[0] : null;
        if (membership is null)
            return (Array.Empty<string>(), null, Array.Empty<string>());
        var perms = membership.Rol == global::OrqelithCommon.Constants.Roles.AdministradorEmpresa
            ? Permissions.BusinessPermissions
            : membership.Rol == global::OrqelithCommon.Constants.Roles.Operador
                ? membership.Permisos.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Intersect(Permissions.OperatorAllowlist, StringComparer.Ordinal).ToArray()
                : Array.Empty<string>();
        return (new[] { membership.Rol }, membership.OrganizacionId, perms);
    }

    // Cambiar de empresa es una accion de la misma sesión autenticada.
    // MFA ya se verifico en el login y NO se vuelve a solicitar por su antiguedad.
    public async Task<AuthResponseDto> ChangeContextAsync(Guid userId, Guid sessionId, Guid orgId)
    {
        if (_db is null || orgId == Guid.Empty || sessionId == Guid.Empty)
            throw new UnauthorizedAppException("Contexto no disponible.");
        var session = await _refreshTokens.FindActiveSessionAsync(userId, sessionId)
            ?? throw new UnauthorizedAppException("La sesión ya no está activa.");
        var user = session.Usuario;
        if (user.TwoFactorEnabled != session.MfaVerificadaUtc.HasValue)
            throw new UnauthorizedAppException("Es necesario iniciar sesión nuevamente.");
        var ctx = await GetContextAsync(user, orgId);
        if (ctx.Organization != orgId || ctx.Roles.Length == 0)
            throw new UnauthorizedAppException("No estás autorizado para esta organización.");
        var now = DateTimeOffset.UtcNow;
        if (!IsCurrentSession(session, now))
            throw new UnauthorizedAppException("Sesión vencida.");
        var refresh = JwtFunctions.NewRefreshToken();
        var replacement = new RefreshToken
        {
            UsuarioId = user.Id, SesionId = sessionId, OrganizacionId = orgId,
            InicioSesionUtc = session.InicioSesionUtc,
            UltimaActividadUtc = now, // Cambio manual de empresa cuenta como accion real.
            MfaVerificadaUtc = session.MfaVerificadaUtc,
            TokenHash = JwtFunctions.Hash(refresh),
            ExpiraUtc = session.InicioSesionUtc!.Value.Add(SessionLimit)
        };
        if (!await _refreshTokens.TryRotateAsync(session.Id, replacement))
            throw new UnauthorizedAppException("La sesión cambió; vuelve a intentar.");
        var access = _jwt.CreateAccessToken(user, ctx.Roles, sessionId,
            ctx.Organization, ctx.Permissions, session.MfaVerificadaUtc,
            session.InicioSesionUtc.Value.Add(SessionLimit));
        return new AuthResponseDto(user.Id, user.Email ?? string.Empty,
            access.Token, access.ExpiresAtUtc, refresh, ctx.Roles);
    }

    public Task<bool> TouchSessionAsync(Guid userId, Guid sessionId) =>
        _refreshTokens.TouchSessionAsync(userId, sessionId);

    // Se comprueban en Auth los permisos contra membresías vivas para impedir
    // que una modificación de rol conserve privilegios por un JWT anterior.
    public async Task<bool> ValidateClaimsAsync(Guid userId, Guid sessionId,
        Guid? orgId, IEnumerable<string> roles, IEnumerable<string> permissions,
        bool hasMfa, DateTimeOffset? mfaTs)
    {
        if (!await _refreshTokens.IsSessionActiveAsync(userId, sessionId)) return false;
        if (_db is null) return false;
        var user = await _users.FindByIdAsync(userId.ToString());
        if (user is null || !user.Activo) return false;
        var stored = await _db.RefreshTokens.AsNoTracking().AnyAsync(r =>
            r.UsuarioId == userId && r.SesionId == sessionId && r.RevocadoUtc == null &&
            r.ExpiraUtc > DateTimeOffset.UtcNow && r.OrganizacionId == orgId &&
            r.InicioSesionUtc.HasValue && r.InicioSesionUtc > DateTimeOffset.UtcNow.AddHours(-8) &&
            r.UltimaActividadUtc.HasValue && r.UltimaActividadUtc > DateTimeOffset.UtcNow.AddMinutes(-30) &&
            r.MfaVerificadaUtc == mfaTs);
        if (!stored) return false;
        var expected = await GetContextAsync(user, orgId);
        if (expected.Organization != orgId ||
            !expected.Roles.ToHashSet(StringComparer.Ordinal).SetEquals(roles) ||
            !expected.Permissions.ToHashSet(StringComparer.Ordinal).SetEquals(permissions)) return false;
        if (hasMfa != mfaTs.HasValue || user.TwoFactorEnabled != hasMfa) return false;
        return true;
    }

    public Task<bool> IsSessionActiveAsync(Guid usuarioId, Guid sesionId) =>
        _refreshTokens.IsSessionActiveAsync(usuarioId, sesionId);

    public Task<IReadOnlyList<SesionDto>> ListSessionsAsync(Guid usuarioId) =>
        _refreshTokens.ListSessionsAsync(usuarioId);

    public Task<OrqelithCommon.Dto.PagedResponseDto<SesionDto>> PageSessionsAsync(Guid usuarioId,
        SesionesListRequestDto request) => _refreshTokens.PageSessionsAsync(usuarioId, request);

    public async Task LogoutSessionAsync(Guid usuarioId, Guid sesionId)
    {
        if (usuarioId == Guid.Empty || sesionId == Guid.Empty)
            throw new UnauthorizedAppException("Sesión inválida.");
        await _refreshTokens.RevokeSessionAsync(usuarioId, sesionId);
    }

    public async Task LogoutAllAsync(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty) throw new UnauthorizedAppException("Usuario inválido.");
        await _refreshTokens.RevokeAllSessionsAsync(usuarioId);
    }

}
