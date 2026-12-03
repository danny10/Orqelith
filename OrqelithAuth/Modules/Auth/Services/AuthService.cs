using System.Threading;
using OrqelithAuth.Modules.Users.Services;
using OrqelithAuth.Modules.MFA.Services;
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
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;

using CompanyRoles = OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.Auth.Services;

public sealed class AuthService : IAuthService
{
    private static readonly PasswordHasher<Usuario> DummyHasher = new();
    private static readonly Usuario DummyUser = new();
    private static readonly string DummyHash = DummyHasher.HashPassword(DummyUser, Guid.NewGuid().ToString("N"));
    private readonly UserManager<Usuario> _users;
    private readonly IUsuarioService _userService;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly JwtFunctions _jwt;
    private readonly IAuthRepository _security;
    private readonly ILogger<AuthService>? _logger;
    private readonly TimeProvider _clock;

    public AuthService(UserManager<Usuario> users, IUsuarioService userService,
        IRefreshTokenRepository refreshTokens, JwtFunctions jwt, IAuthRepository security, ILogger<AuthService>? logger = null, TimeProvider? clock = null)
    {
        _users = users;
        _userService = userService;
        _refreshTokens = refreshTokens;
        _jwt = jwt;
        _security = security;
        _logger = logger;
        _clock = clock ?? TimeProvider.System;
    }

    public Task<UsuarioDto> RegisterAsync(RegisterDto dto) =>
        Task.FromException<UsuarioDto>(new ForbiddenAppException("El registro requiere una invitación de una organización."));

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto, string? trace = null)
    {
        var started = _clock.GetTimestamp();
        try
        {
            return await LoginTransactionAsync(dto, trace ?? Guid.NewGuid().ToString("N"));
        }
        catch (UnauthorizedAppException exception) when (LoginFailureTiming.IsGenericRejection(exception))
        {
            // The transaction and account lock have already been disposed. Do not hold SQL resources during padding.
            await LoginFailureTiming.PadAsync(_clock, started);
            throw;
        }
    }

    // Do not use RequestAborted here: failed-attempt updates and MFA consumption must commit or roll back together.
    private async Task<AuthResponseDto> LoginTransactionAsync(LoginDto dto, string trace)
    {
        // SQL application lock serializes failed-count updates for the same normalized account across API instances.
        await using var transaction = await BeginSecurityTransaction();
        await _security.LockAccountAsync(_users.NormalizeEmail(dto.Email.Trim()) ?? dto.Email.Trim().ToUpperInvariant());
        try
        {
            var result = await LoginCoreAsync(dto, trace);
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

    private async Task<AuthResponseDto> LoginCoreAsync(LoginDto dto, string trace)
    {
        var user = await _userService.FindByEmailAsync(dto.Email.Trim());
        if (user is null || (_users.SupportsUserLockout && await _users.IsLockedOutAsync(user)))
        {
            _ = DummyHasher.VerifyHashedPassword(DummyUser, DummyHash, dto.Password);
            throw new UnauthorizedAppException(LoginFailureTiming.GenericMessage);
        }

        if (!await _users.CheckPasswordAsync(user, dto.Password))
            await RejectLoginAsync(user);
        DateTimeOffset? mfaVerifiedUtc = null;
        if (user.TwoFactorEnabled)
        {
            // Solicitar el segundo factor no constituye un intento fallido.
            if (string.IsNullOrWhiteSpace(dto.CodigoMfa))
                throw new UnauthorizedAppException("Código MFA requerido.", "MFA_REQUIRED");

            if (!await MfaCredentialService.ConsumeLoginFactorAsync(_users, user, dto.CodigoMfa, _clock))
                await RejectLoginAsync(user);
            // A recovery credential has already been consumed under the account lock.
            // Expected access rejections commit that consumption, so audit it before checking admission.
            if (MfaCredentialService.IsRecoveryCode(dto.CodigoMfa))
                await _security.RecordRecoveryCodeUseAsync(user.Id, trace);
            mfaVerifiedUtc = DateTimeOffset.FromUnixTimeSeconds(_clock.GetUtcNow().ToUnixTimeSeconds());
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

    private async Task RejectLoginAsync(Usuario user)
    {
        if (_users.SupportsUserLockout)
        {
            var failed = await _users.AccessFailedAsync(user);
            if (!failed.Succeeded)
                throw new BusinessException("No fue posible actualizar el bloqueo de la cuenta.");
            if (await _users.IsLockedOutAsync(user))
                _logger?.LogWarning("Auth event {EventCode}", "ACCOUNT_LOCKED");
        }
        throw new UnauthorizedAppException(LoginFailureTiming.GenericMessage);
    }

    private Task<IDbContextTransaction> BeginSecurityTransaction() => _security.BeginAsync();

    private async Task RequireLoginAccessAsync(Usuario user)
    {
        if (user.CuentaPersonal)
        {
            await RequireMembershipAsync(user);
            return;
        }
        if (!user.Activo && !user.SuspendidoPorOrganizacion)
            throw new UnauthorizedAppException("Tu cuenta está desactivada. Comunícate con el administrador.", "ACCOUNT_DISABLED");
        if (!await _users.IsInRoleAsync(user, CompanyRoles.AdministradorGlobal))
        {
            var memberships = await _security.MembershipStatesAsync(user.Id);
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

    private async Task RequireMembershipAsync(Usuario user, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!await _security.UserActiveAsync(user.Id, ct))
            throw new UnauthorizedAppException("Cuenta no disponible.");
        if (user.CuentaPersonal)
        {
            // Fail closed on inconsistent imported data. Personal accounts cannot inherit any business or global role.
            if (user.SuspendidoPorOrganizacion || !user.AccesoHabilitado ||
                await _security.HasMembershipAsync(user.Id, ct) ||
                await _security.HasRoleAsync(user.Id, ct))
                throw new UnauthorizedAppException("Cuenta personal no disponible.");
            return;
        }
        if (await _users.IsInRoleAsync(user, CompanyRoles.AdministradorGlobal))
            return;
        if (!await _security.HasActiveMembershipAsync(user.Id, ct))
            throw new UnauthorizedAppException("No tienes una organización activa asignada.");
    }

    private async Task<AuthResponseDto> ResponseAsync(Usuario user, string access, DateTimeOffset expires, string refresh,
        string[] roles, Guid? org, Guid? context)
    {
        var name = org.HasValue ? await _security.OrganizationNameAsync(org.Value) : null;
        return new AuthResponseDto(user.Id, user.Email ?? string.Empty, access, expires, refresh, roles, org, name, context, user.CambioContrasenaPendiente, user.CuentaPersonal);
    }

    private static bool IsCurrentSession(RefreshToken session, DateTimeOffset now) =>
        session.SesionId.HasValue && session.RevocadoUtc is null &&
        SessionPolicy.IsWithinLifetime(session.InicioSesionUtc, session.UltimaActividadUtc, session.ExpiraUtc, now);

    private static readonly TimeSpan RefreshDeliveryWindow = TimeSpan.FromSeconds(15);

    // Rotation and bounded delivery recovery are one security transaction, independent of browser disconnects.
    public async Task<AuthResponseDto> RefreshAsync(RefreshTokenDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RefreshToken))
            throw new UnauthorizedAppException("Refresh token inválido o vencido.");
        var originalHash = JwtFunctions.Hash(dto.RefreshToken);
        await using var transaction = await BeginSecurityTransaction();
        // A page unload releases Web Locks before SQL necessarily finishes. Serialize
        // requests for the same credential across API instances before reading its state.
        await _security.LockRefreshAsync(originalHash);
        var existing = await _refreshTokens.FindByHashAsync(originalHash);
        var now = _clock.GetUtcNow();
        var attempt = dto.BrowserAttempt;
        var refresh = attempt is null ? JwtFunctions.NewRefreshToken() : _jwt.DeriveBrowserRefresh(originalHash, attempt);
        var recovered = existing?.RevocadoUtc is not null;
        if (existing?.RevocadoUtc is DateTimeOffset revoked)
            (existing, refresh) = await RecoverRefreshAsync(existing, revoked, now, attempt, refresh);
        if (existing is null || !IsCurrentSession(existing, now) || !existing.Usuario.Activo ||
            (_users.SupportsUserLockout && await _users.IsLockedOutAsync(existing.Usuario)) ||
            existing.Usuario.TwoFactorEnabled != existing.MfaVerificadaUtc.HasValue)
            throw new UnauthorizedAppException("Refresh token inválido o vencido.");

        await RequireMembershipAsync(existing.Usuario);
        if (existing.ContextoId is null)
            throw new UnauthorizedAppException("Inicia sesión nuevamente por actualización de seguridad.");
        var accessContext = await GetContextAsync(existing.Usuario, existing.OrganizacionId);
        if (accessContext.Organization != existing.OrganizacionId || (existing.OrganizacionId.HasValue && accessContext.Roles.Length == 0))
            throw new UnauthorizedAppException("La membresía fue revocada o la sesión perdió autorización.");
        if (!recovered)
            await RotateRefreshAsync(existing, refresh);
        // Recheck the wall-clock bounds before issuing a JWT, including on recovery.
        if (existing.InicioSesionUtc!.Value.Add(SessionPolicy.AbsoluteLimit) <= _clock.GetUtcNow() ||
            existing.UltimaActividadUtc!.Value.Add(SessionPolicy.IdleLimit) <= _clock.GetUtcNow())
            throw new UnauthorizedAppException("Refresh token inválido o vencido.");
        var access = _jwt.CreateAccessToken(existing.Usuario, accessContext.Roles, existing.SesionId!.Value,
            accessContext.Organization, accessContext.Permissions,
            existing.MfaVerificadaUtc, existing.InicioSesionUtc.Value.Add(SessionPolicy.AbsoluteLimit), existing.ContextoId);
        var result = await ResponseAsync(existing.Usuario, access.Token, access.ExpiresAtUtc, refresh, accessContext.Roles, accessContext.Organization, existing.ContextoId);
        if (transaction != null)
            await transaction.CommitAsync();
        if (recovered)
            _logger?.LogInformation("Auth event {EventCode} {UserId} {SessionId}", "REFRESH_DELIVERY_RECOVERED", existing.UsuarioId, existing.SesionId);
        return result;
    }

    private async Task RotateRefreshAsync(RefreshToken existing, string refresh)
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
            ExpiraUtc = existing.InicioSesionUtc!.Value.Add(SessionPolicy.AbsoluteLimit)
        };
        if (!await _refreshTokens.TryRotateAsync(existing.Id, replacement))
            throw new UnauthorizedAppException("Refresh token inválido o vencido.");
    }

    private async Task<(RefreshToken Successor, string Refresh)> RecoverRefreshAsync(RefreshToken existing, DateTimeOffset revoked,
        DateTimeOffset now, BrowserRefreshAttempt? attempt, string refresh)
    {
        // Never reactivate an old token. Only recover the exact already-issued successor
        // with the original browser proof, exact attempt id, and a bounded delivery window.
        RefreshToken? successor = null;
        if (attempt is not null && revoked <= now && now - revoked <= RefreshDeliveryWindow)
        {
            successor = await _refreshTokens.FindByHashAsync(JwtFunctions.Hash(refresh));
            if (successor is null && _jwt.DeriveLegacyBrowserRefresh(existing.TokenHash, attempt) is { } legacy)
            {
                successor = await _refreshTokens.FindByHashAsync(JwtFunctions.Hash(legacy));
                if (successor is not null)
                    refresh = legacy;
            }
        }
        if (successor is null || !IsCurrentSession(successor, now) ||
            successor.UsuarioId != existing.UsuarioId || successor.SesionId != existing.SesionId ||
            successor.ContextoId != existing.ContextoId || successor.OrganizacionId != existing.OrganizacionId ||
            successor.InicioSesionUtc != existing.InicioSesionUtc || successor.MfaVerificadaUtc != existing.MfaVerificadaUtc)
        {
            _logger?.LogWarning("Auth event {EventCode}", "REFRESH_REUSE_REJECTED");
            throw new UnauthorizedAppException("Refresh token inválido o vencido.");
        }
        return (successor, refresh);
    }

    // Crea una unica sesión lógica al completar el login.
    private async Task<AuthResponseDto> IssueTokensAsync(Usuario user, Guid? orgId = null,
        DateTimeOffset? mfaUtc = null)
    {
        var ctx = await GetContextAsync(user, orgId);
        var now = _clock.GetUtcNow();
        var sessionEnd = now.Add(SessionPolicy.AbsoluteLimit);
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
        Usuario user, Guid? selectedOrgId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (user.CuentaPersonal)
        {
            await RequireMembershipAsync(user, ct);
            if (selectedOrgId.HasValue)
                throw new UnauthorizedAppException("Una cuenta personal no tiene contexto empresarial.");
            return (Array.Empty<string>(), null, Array.Empty<string>());
        }
        if (user.CambioContrasenaPendiente)
            return (Array.Empty<string>(), null, Array.Empty<string>());
        var identityRoles = await _users.GetRolesAsync(user);
        var global = identityRoles.Contains(CompanyRoles.AdministradorGlobal, StringComparer.Ordinal);
        if (global)
        {
            if (selectedOrgId is Guid org && !await _security.OrganizationActiveAsync(org, ct))
                throw new UnauthorizedAppException("Organización no disponible.");
            return (new[] { CompanyRoles.AdministradorGlobal }, selectedOrgId, Permissions.GlobalPermissions);
        }
        if (!user.AccesoHabilitado)
            return (Array.Empty<string>(), null, Array.Empty<string>());
        var memberships = await _security.ActiveMembershipsAsync(user.Id, ct);
        var membership = selectedOrgId.HasValue
            ? memberships.SingleOrDefault(x => x.OrganizacionId == selectedOrgId)
            : memberships.Count == 1 ? memberships[0] : null;
        if (membership is null || membership.Rol is not (CompanyRoles.AdministradorEmpresa or CompanyRoles.Operador or CompanyRoles.Consulta))
            return (Array.Empty<string>(), null, Array.Empty<string>());
        var perms = membership.Rol == CompanyRoles.AdministradorEmpresa
            ? Permissions.BusinessPermissions
            : membership.Rol == CompanyRoles.Operador
                ? membership.Permisos.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Intersect(Permissions.OperatorAllowlist, StringComparer.Ordinal).ToArray()
                : Permissions.ConsultaAllowlist;
        return (new[] { membership.Rol }, membership.OrganizacionId, perms);
    }

    // Cambiar de empresa es una accion de la misma sesión autenticada.
    // MFA ya se verifico en el login y NO se vuelve a solicitar por su antiguedad.
    public async Task<AuthResponseDto> ChangeContextAsync(Guid userId, Guid sessionId, Guid? orgId, Guid? expectedContext = null, string? refreshProof = null)
    {
        if (orgId == Guid.Empty || sessionId == Guid.Empty)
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
        if (!orgId.HasValue && !await _users.IsInRoleAsync(user, CompanyRoles.AdministradorGlobal))
            throw new UnauthorizedAppException("Solo el Administrador Global puede salir al contexto global.");
        var contextId = Guid.NewGuid();
        if (user.TwoFactorEnabled != session.MfaVerificadaUtc.HasValue)
            throw new UnauthorizedAppException("Es necesario iniciar sesión nuevamente.");
        if (orgId.HasValue && await _users.IsInRoleAsync(user, CompanyRoles.AdministradorGlobal) && !session.MfaVerificadaUtc.HasValue)
            throw new ForbiddenAppException("Activa MFA para ingresar a una organización.");
        var ctx = await GetContextAsync(user, orgId);
        if (ctx.Organization != orgId || ctx.Roles.Length == 0)
            throw new UnauthorizedAppException("No estás autorizado para esta organización.");
        var now = _clock.GetUtcNow();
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
            ExpiraUtc = session.InicioSesionUtc!.Value.Add(SessionPolicy.AbsoluteLimit)
        };
        if (!await _refreshTokens.TryRotateAsync(session.Id, replacement))
            throw new UnauthorizedAppException("La sesión cambió; vuelve a intentar.");
        var access = _jwt.CreateAccessToken(user, ctx.Roles, sessionId,
            ctx.Organization, ctx.Permissions, session.MfaVerificadaUtc,
            session.InicioSesionUtc.Value.Add(SessionPolicy.AbsoluteLimit), contextId);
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
        bool hasMfa, DateTimeOffset? mfaTs, Guid? contextId = null, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (!await _refreshTokens.IsSessionActiveAsync(userId, sessionId, ct))
            return false;
        var user = await _users.FindByIdAsync(userId.ToString());
        ct.ThrowIfCancellationRequested();
        if (user is null || !user.Activo || contextId is null)
            return false;
        try
        {
            await RequireMembershipAsync(user, ct);
        }
        catch (UnauthorizedAppException)
        {
            return false;
        }
        var stored = await _security.StoredClaimsAsync(userId, sessionId, orgId, mfaTs, contextId, ct);
        if (!stored)
            return false;
        (string[] Roles, Guid? Organization, string[] Permissions) expected;
        try
        {
            expected = await GetContextAsync(user, orgId, ct);
        }
        catch (UnauthorizedAppException)
        {
            return false;
        }
        ct.ThrowIfCancellationRequested();
        if (expected.Organization != orgId ||
            !expected.Roles.ToHashSet(StringComparer.Ordinal).SetEquals(roles) ||
            !expected.Permissions.ToHashSet(StringComparer.Ordinal).SetEquals(permissions))
            return false;
        if (hasMfa != mfaTs.HasValue || user.TwoFactorEnabled != hasMfa)
            return false;
        return true;
    }

    public Task<bool> IsSessionActiveAsync(Guid usuarioId, Guid sesionId, CancellationToken ct = default) =>
        _refreshTokens.IsSessionActiveAsync(usuarioId, sesionId, ct);

    public Task<IReadOnlyList<SesionDto>> GetSessionsAsync(Guid usuarioId, SesionesListRequestDto request, System.Threading.CancellationToken ct) => _refreshTokens.GetSessionsAsync(usuarioId, request, ct);
    public Task<OrqelithCommon.Dto.PagedResponseDto<SesionDto>> PageSessionsAsync(Guid usuarioId,
        SesionesListRequestDto request, System.Threading.CancellationToken ct = default) => _refreshTokens.PageSessionsAsync(usuarioId, request, ct);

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
