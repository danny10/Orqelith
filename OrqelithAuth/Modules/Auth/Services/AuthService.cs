using System;
using System.Linq;
using System.Data;
using Microsoft.EntityFrameworkCore.Storage;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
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
    private readonly ILogger<AuthService>? _logger;

    public AuthService(UserManager<Usuario> users, IUsuarioRepository repository,
        IRefreshTokenRepository refreshTokens, JwtFunctions jwt, AuthDbContext? db = null, ILogger<AuthService>? logger = null)
    {
        _users = users;
        _repository = repository;
        _refreshTokens = refreshTokens;
        _jwt = jwt;
        _db = db;
        _logger = logger;
    }

    public Task<UsuarioDto> RegisterAsync(RegisterDto dto) =>
        Task.FromException<UsuarioDto>(new ForbiddenAppException("El registro requiere una invitación de una organización."));

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        // SQL application lock serializes failed-count updates for the same normalized account across API instances.
        await using var transaction = await BeginSecurityTransaction();
        if (_db is not null)
        {
            await AccountSecurityLock.AcquireAsync(_db, _users.NormalizeEmail(dto.Email.Trim()) ?? dto.Email.Trim().ToUpperInvariant());
        }
        try
        {
            var result = await LoginCoreAsync(dto);
            if (transaction is not null)
                await transaction.CommitAsync();
            return result;
        }
        catch (UnauthorizedAppException)
        {
            // Expected authentication failures may have persisted AccessFailedCount. Do not roll them back.
            if (transaction is not null)
                await transaction.CommitAsync();
            throw;
        }
    }

    private async Task<AuthResponseDto> LoginCoreAsync(LoginDto dto)
    {
        var user = await _repository.FindByEmailAsync(dto.Email.Trim());
        if (user is null)
            throw new UnauthorizedAppException("Credenciales inválidas.");
        if (_users.SupportsUserLockout && await _users.IsLockedOutAsync(user))
            throw new UnauthorizedAppException(user.Activo ? "Cuenta temporalmente bloqueada. Intente más tarde." : "Credenciales inválidas.");

        if (!await _users.CheckPasswordAsync(user, dto.Password))
        {
            if (_users.SupportsUserLockout)
            {
                var failed = await _users.AccessFailedAsync(user);
                if (!failed.Succeeded)
                    throw new BusinessException("No fue posible actualizar el bloqueo de la cuenta.");
                if (await _users.IsLockedOutAsync(user))
                {
                    _logger?.LogWarning("Auth event {EventCode} {UserId}", "ACCOUNT_LOCKED", user.Id);
                    throw new UnauthorizedAppException(user.Activo ? "Cuenta temporalmente bloqueada. Intente más tarde." : "Credenciales inválidas.");
                }
            }
            throw new UnauthorizedAppException("Credenciales inválidas.");
        }
        DateTimeOffset? mfaVerifiedUtc = null;
        if (user.TwoFactorEnabled)
        {
            // Solicitar el segundo factor no constituye un intento fallido.
            if (string.IsNullOrWhiteSpace(dto.CodigoMfa))
                throw new UnauthorizedAppException("Código MFA requerido.", "MFA_REQUIRED");

            if (!await _users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, dto.CodigoMfa))
            {
                if (_users.SupportsUserLockout)
                {
                    var failed = await _users.AccessFailedAsync(user);
                    if (!failed.Succeeded)
                        throw new BusinessException("No fue posible actualizar el bloqueo de la cuenta.");
                    if (await _users.IsLockedOutAsync(user))
                    {
                        _logger?.LogWarning("Auth event {EventCode} {UserId}", "ACCOUNT_LOCKED", user.Id);
                        throw new UnauthorizedAppException(user.Activo ? "Cuenta temporalmente bloqueada. Intente más tarde." : "Credenciales inválidas.");
                    }
                }
                throw new UnauthorizedAppException("Credenciales o segundo factor inválidos.");
            }
            mfaVerifiedUtc = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }
        await RequireLoginAccessAsync(user);
        if (_users.SupportsUserLockout && await _users.GetAccessFailedCountAsync(user) > 0)
        {
            var reset = await _users.ResetAccessFailedCountAsync(user);
            if (!reset.Succeeded)
                throw new BusinessException("No fue posible restablecer los intentos de acceso.");
        }
        return await IssueTokensAsync(user, null, mfaVerifiedUtc);
    }

    private async Task<IDbContextTransaction?> BeginSecurityTransaction() => _db is null ? null :
        await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

    private async Task RequireLoginAccessAsync(Usuario user)
    {
        if (user.CuentaPersonal)
        {
            await RequireMembershipAsync(user);
            return;
        }
        if (!user.Activo && !user.SuspendidoPorOrganizacion)
            throw new UnauthorizedAppException("Tu cuenta está desactivada. Comunícate con el administrador.", "ACCOUNT_DISABLED");
        if (_db is not null && !await _users.IsInRoleAsync(user, global::OrqelithCommon.Constants.Roles.AdministradorGlobal))
        {
            var memberships = await _db.Membresias.AsNoTracking().Where(m => m.UsuarioId == user.Id).Select(m => new
            {
                m.Activa,
                OrganizacionActiva = m.Organizacion.Activa
            }).ToListAsync();
            if (!memberships.Any(m => m.Activa && m.OrganizacionActiva))
            {
                if (memberships.Any(m => m.Activa && !m.OrganizacionActiva))
                    throw new UnauthorizedAppException("Tus organizaciones autorizadas están desactivadas. Comunícate con el administrador.", "ORGANIZATION_DISABLED");
                throw new UnauthorizedAppException("No tienes membresías empresariales activas. Solicita la reactivación de tu acceso.", "MEMBERSHIP_DISABLED");
            }
        }
        if (!user.Activo)
            throw new UnauthorizedAppException("Tu cuenta está desactivada. Comunícate con el administrador.", "ACCOUNT_DISABLED");
        await RequireMembershipAsync(user);
    }

    private async Task RequireMembershipAsync(Usuario user)
    {
        if (_db is null)
            return;
        if (!await _db.Users.AnyAsync(u => u.Id == user.Id && u.Activo))
            throw new UnauthorizedAppException("Cuenta no disponible.");
        if (user.CuentaPersonal)
        {
            // Fail closed on inconsistent imported data. Personal accounts cannot inherit any business or global role.
            if (user.SuspendidoPorOrganizacion || !user.AccesoHabilitado ||
                await _db.Membresias.AnyAsync(m => m.UsuarioId == user.Id) ||
                await _db.UserRoles.AnyAsync(r => r.UserId == user.Id))
                throw new UnauthorizedAppException("Cuenta personal no disponible.");
            return;
        }
        if (await _users.IsInRoleAsync(user, global::OrqelithCommon.Constants.Roles.AdministradorGlobal))
            return;
        if (!await _db.Membresias.AnyAsync(m => m.UsuarioId == user.Id && m.Activa && m.Organizacion.Activa))
            throw new UnauthorizedAppException("No tienes una organización activa asignada.");
    }

    private async Task<AuthResponseDto> ResponseAsync(Usuario user, string access, DateTimeOffset expires, string refresh,
        string[] roles, Guid? org, Guid? context)
    {
        var name = _db is not null && org.HasValue ? await _db.Organizaciones.Where(o => o.Id == org.Value)
            .Select(o => o.Nombre).SingleOrDefaultAsync() : null;
        return new AuthResponseDto(user.Id, user.Email ?? string.Empty, access, expires, refresh, roles, org, name, context, user.CambioContrasenaPendiente, user.CuentaPersonal);
    }

    private static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan SessionLimit = TimeSpan.FromHours(8);

    private static bool IsCurrentSession(RefreshToken session, DateTimeOffset now) =>
        session.SesionId.HasValue && session.RevocadoUtc is null &&
        session.InicioSesionUtc.HasValue && session.UltimaActividadUtc.HasValue &&
        session.InicioSesionUtc.Value <= now && session.InicioSesionUtc.Value > now - SessionLimit &&
        session.UltimaActividadUtc.Value <= now && session.UltimaActividadUtc.Value > now - IdleLimit &&
        session.ExpiraUtc > now;

    private static readonly TimeSpan RefreshDeliveryWindow = TimeSpan.FromSeconds(15);

    public async Task<AuthResponseDto> RefreshAsync(RefreshTokenDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RefreshToken))
            throw new UnauthorizedAppException("Refresh token inválido o vencido.");
        var originalHash = JwtFunctions.Hash(dto.RefreshToken);
        await using var transaction = await BeginSecurityTransaction();
        if (_db is not null)
        {
            // A page unload releases Web Locks before SQL necessarily finishes. Serialize
            // requests for the same credential across API instances before reading its state.
            var resource = "Orqelith.Refresh." + originalHash;
            await _db.Database.ExecuteSqlInterpolatedAsync($@"
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
                IF @result < 0 THROW 51002, 'Refresh security lock unavailable.', 1;");
        }
        var existing = await _refreshTokens.FindByHashAsync(originalHash);
        var now = DateTimeOffset.UtcNow;
        var attempt = dto.BrowserAttempt;
        var refresh = attempt is null ? JwtFunctions.NewRefreshToken() : _jwt.DeriveBrowserRefresh(originalHash, attempt);
        var recovered = false;
        if (existing?.RevocadoUtc is DateTimeOffset revoked)
        {
            // Never reactivate an old token. Only recover the exact already-issued successor
            // with the original browser proof, exact attempt id, and a bounded delivery window.
            RefreshToken? successor = null;
            if (attempt is not null && revoked <= now && now - revoked <= RefreshDeliveryWindow)
                successor = await _refreshTokens.FindByHashAsync(JwtFunctions.Hash(refresh));
            if (successor is null || !IsCurrentSession(successor, now) ||
                successor.UsuarioId != existing.UsuarioId || successor.SesionId != existing.SesionId ||
                successor.ContextoId != existing.ContextoId || successor.OrganizacionId != existing.OrganizacionId ||
                successor.InicioSesionUtc != existing.InicioSesionUtc || successor.MfaVerificadaUtc != existing.MfaVerificadaUtc)
            {
                _logger?.LogWarning("Auth event {EventCode} {UserId} {SessionId}", "REFRESH_REUSE_REJECTED", existing.UsuarioId, existing.SesionId);
                throw new UnauthorizedAppException("Refresh token inválido o vencido.");
            }
            existing = successor;
            recovered = true;
        }
        if (existing is null || !IsCurrentSession(existing, now) || !existing.Usuario.Activo ||
            (_users.SupportsUserLockout && await _users.IsLockedOutAsync(existing.Usuario)) ||
            existing.Usuario.TwoFactorEnabled != existing.MfaVerificadaUtc.HasValue)
            throw new UnauthorizedAppException("Refresh token inválido o vencido.");

        await RequireMembershipAsync(existing.Usuario);
        if (_db != null && existing.ContextoId is null)
            throw new UnauthorizedAppException("Inicia sesión nuevamente por actualización de seguridad.");
        var accessContext = await GetContextAsync(existing.Usuario, existing.OrganizacionId);
        if (accessContext.Organization != existing.OrganizacionId || (existing.OrganizacionId.HasValue && accessContext.Roles.Length == 0))
            throw new UnauthorizedAppException("La membresía fue revocada o la sesión perdió autorización.");
        if (!recovered)
        {
            var replacement = new RefreshToken
            {
                UsuarioId = existing.UsuarioId,
                SesionId = existing.SesionId,
                OrganizacionId = existing.OrganizacionId,
                ContextoId = existing.ContextoId,
                MfaVerificadaUtc = existing.MfaVerificadaUtc,
                InicioSesionUtc = existing.InicioSesionUtc,
                UltimaActividadUtc = existing.UltimaActividadUtc, // refresh NO cuenta como actividad.
                TokenHash = JwtFunctions.Hash(refresh),
                ExpiraUtc = existing.InicioSesionUtc!.Value.Add(SessionLimit)
            };
            if (!await _refreshTokens.TryRotateAsync(existing.Id, replacement))
                throw new UnauthorizedAppException("Refresh token inválido o vencido.");
        }
        // Recheck the wall-clock bounds before issuing a JWT, including on recovery.
        if (existing.InicioSesionUtc!.Value.Add(SessionLimit) <= DateTimeOffset.UtcNow ||
            existing.UltimaActividadUtc!.Value.Add(IdleLimit) <= DateTimeOffset.UtcNow)
            throw new UnauthorizedAppException("Refresh token inválido o vencido.");
        var access = _jwt.CreateAccessToken(existing.Usuario, accessContext.Roles, existing.SesionId!.Value,
            accessContext.Organization, accessContext.Permissions,
            existing.MfaVerificadaUtc, existing.InicioSesionUtc.Value.Add(SessionLimit), existing.ContextoId);
        var result = await ResponseAsync(existing.Usuario, access.Token, access.ExpiresAtUtc, refresh, accessContext.Roles, accessContext.Organization, existing.ContextoId);
        if (transaction != null)
            await transaction.CommitAsync();
        if (recovered)
            _logger?.LogInformation("Auth event {EventCode} {UserId} {SessionId}", "REFRESH_DELIVERY_RECOVERED", existing.UsuarioId, existing.SesionId);
        return result;
    }

    // Crea una unica sesión lógica al completar el login.
    private async Task<AuthResponseDto> IssueTokensAsync(Usuario user, Guid? orgId = null,
        DateTimeOffset? mfaUtc = null)
    {
        var ctx = await GetContextAsync(user, orgId);
        var now = DateTimeOffset.UtcNow;
        var sessionEnd = now.Add(SessionLimit);
        var sesionId = Guid.NewGuid();
        var contextId = Guid.NewGuid();
        var access = _jwt.CreateAccessToken(user, ctx.Roles, sesionId,
            ctx.Organization, ctx.Permissions, mfaUtc, sessionEnd, contextId);
        var refresh = JwtFunctions.NewRefreshToken();
        await _refreshTokens.AddAsync(new RefreshToken
        {
            UsuarioId = user.Id,
            SesionId = sesionId,
            OrganizacionId = ctx.Organization,
            ContextoId = contextId,
            MfaVerificadaUtc = mfaUtc,
            InicioSesionUtc = now,
            UltimaActividadUtc = now,
            FechaCreacionUtc = now,
            TokenHash = JwtFunctions.Hash(refresh),
            ExpiraUtc = sessionEnd
        });
        await _refreshTokens.SaveChangesAsync();
        return await ResponseAsync(user, access.Token, access.ExpiresAtUtc, refresh, ctx.Roles, ctx.Organization, contextId);
    }

    private async Task<(string[] Roles, Guid? Organization, string[] Permissions)> GetContextAsync(
        Usuario user, Guid? selectedOrgId)
    {
        if (user.CuentaPersonal)
        {
            await RequireMembershipAsync(user);
            if (selectedOrgId.HasValue)
                throw new UnauthorizedAppException("Una cuenta personal no tiene contexto empresarial.");
            return (Array.Empty<string>(), null, Array.Empty<string>());
        }
        if (user.CambioContrasenaPendiente)
            return (Array.Empty<string>(), null, Array.Empty<string>());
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
        if (!user.AccesoHabilitado)
            return (Array.Empty<string>(), null, Array.Empty<string>());
        var memberships = await _db.Membresias.AsNoTracking().Include(m => m.Organizacion)
            .Where(m => m.UsuarioId == user.Id && m.Activa && m.Organizacion.Activa)
            .ToListAsync();
        var membership = selectedOrgId.HasValue
            ? memberships.SingleOrDefault(x => x.OrganizacionId == selectedOrgId)
            : memberships.Count == 1 ? memberships[0] : null;
        if (membership is null || membership.Rol is not (global::OrqelithCommon.Constants.Roles.AdministradorEmpresa or global::OrqelithCommon.Constants.Roles.Operador or global::OrqelithCommon.Constants.Roles.Consulta))
            return (Array.Empty<string>(), null, Array.Empty<string>());
        var perms = membership.Rol == global::OrqelithCommon.Constants.Roles.AdministradorEmpresa
            ? Permissions.BusinessPermissions
            : membership.Rol == global::OrqelithCommon.Constants.Roles.Operador
                ? membership.Permisos.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Intersect(Permissions.OperatorAllowlist, StringComparer.Ordinal).ToArray()
                : Permissions.ConsultaAllowlist;
        return (new[] { membership.Rol }, membership.OrganizacionId, perms);
    }

    // Cambiar de empresa es una accion de la misma sesión autenticada.
    // MFA ya se verifico en el login y NO se vuelve a solicitar por su antiguedad.
    public async Task<AuthResponseDto> ChangeContextAsync(Guid userId, Guid sessionId, Guid? orgId, Guid? expectedContext = null, string? refreshProof = null)
    {
        if (_db is null || orgId == Guid.Empty || sessionId == Guid.Empty)
            throw new UnauthorizedAppException("Contexto no disponible.");
        await using var transaction = await BeginSecurityTransaction();
        var session = await _refreshTokens.FindActiveSessionAsync(userId, sessionId)
            ?? throw new UnauthorizedAppException("La sesión ya no está activa.");
        if (expectedContext is null || session.ContextoId != expectedContext)
            throw new ConflictException("La sesión cambió; actualiza el contexto.");
        if (refreshProof is not null && !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(session.TokenHash), System.Text.Encoding.UTF8.GetBytes(JwtFunctions.Hash(refreshProof))))
            throw new UnauthorizedAppException("La credencial de renovación no corresponde a esta sesión.");
        var user = session.Usuario;
        await RequireMembershipAsync(user);
        if (!orgId.HasValue && !await _users.IsInRoleAsync(user, global::OrqelithCommon.Constants.Roles.AdministradorGlobal))
            throw new UnauthorizedAppException("Solo el Administrador Global puede salir al contexto global.");
        var contextId = Guid.NewGuid();
        if (user.TwoFactorEnabled != session.MfaVerificadaUtc.HasValue)
            throw new UnauthorizedAppException("Es necesario iniciar sesión nuevamente.");
        if (orgId.HasValue && await _users.IsInRoleAsync(user, global::OrqelithCommon.Constants.Roles.AdministradorGlobal) && !session.MfaVerificadaUtc.HasValue)
            throw new ForbiddenAppException("Activa MFA para ingresar a una organización.");
        var ctx = await GetContextAsync(user, orgId);
        if (ctx.Organization != orgId || ctx.Roles.Length == 0)
            throw new UnauthorizedAppException("No estás autorizado para esta organización.");
        var now = DateTimeOffset.UtcNow;
        if (!IsCurrentSession(session, now))
            throw new UnauthorizedAppException("Sesión vencida.");
        var refresh = JwtFunctions.NewRefreshToken();
        var replacement = new RefreshToken
        {
            UsuarioId = user.Id,
            SesionId = sessionId,
            OrganizacionId = orgId,
            ContextoId = contextId,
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
            session.InicioSesionUtc.Value.Add(SessionLimit), contextId);
        var result = await ResponseAsync(user, access.Token, access.ExpiresAtUtc, refresh, ctx.Roles, ctx.Organization, contextId);
        if (transaction != null)
            await transaction.CommitAsync();
        return result;
    }

    public Task<bool> TouchSessionAsync(Guid userId, Guid sessionId) =>
        _refreshTokens.TouchSessionAsync(userId, sessionId);

    // Se comprueban en Auth los permisos contra membresías vivas para impedir
    // que una modificación de rol conserve privilegios por un JWT anterior.
    public async Task<bool> ValidateClaimsAsync(Guid userId, Guid sessionId,
        Guid? orgId, IEnumerable<string> roles, IEnumerable<string> permissions,
        bool hasMfa, DateTimeOffset? mfaTs, Guid? contextId = null)
    {
        if (!await _refreshTokens.IsSessionActiveAsync(userId, sessionId))
            return false;
        if (_db is null)
            return false;
        var user = await _users.FindByIdAsync(userId.ToString());
        if (user is null || !user.Activo || contextId is null)
            return false;
        try
        {
            await RequireMembershipAsync(user);
        }
        catch (UnauthorizedAppException)
        {
            return false;
        }
        var stored = await _db.RefreshTokens.AsNoTracking().AnyAsync(r =>
            r.UsuarioId == userId && r.SesionId == sessionId && r.RevocadoUtc == null &&
            r.ExpiraUtc > DateTimeOffset.UtcNow && r.OrganizacionId == orgId &&
            r.InicioSesionUtc.HasValue && r.InicioSesionUtc > DateTimeOffset.UtcNow.AddHours(-8) &&
            r.UltimaActividadUtc.HasValue && r.UltimaActividadUtc > DateTimeOffset.UtcNow.AddMinutes(-30) &&
            r.MfaVerificadaUtc == mfaTs && r.ContextoId == contextId);
        if (!stored)
            return false;
        (string[] Roles, Guid? Organization, string[] Permissions) expected;
        try
        {
            expected = await GetContextAsync(user, orgId);
        }
        catch (UnauthorizedAppException)
        {
            return false;
        }
        if (expected.Organization != orgId ||
            !expected.Roles.ToHashSet(StringComparer.Ordinal).SetEquals(roles) ||
            !expected.Permissions.ToHashSet(StringComparer.Ordinal).SetEquals(permissions))
            return false;
        if (hasMfa != mfaTs.HasValue || user.TwoFactorEnabled != hasMfa)
            return false;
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
        if (usuarioId == Guid.Empty)
            throw new UnauthorizedAppException("Usuario inválido.");
        await _refreshTokens.RevokeAllSessionsAsync(usuarioId);
    }

}
