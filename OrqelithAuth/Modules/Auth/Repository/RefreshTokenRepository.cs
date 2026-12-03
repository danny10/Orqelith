using OrqelithCommon.Helpers;
using System.Threading;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithCommon.Dto;
using OrqelithCommon.Security;
using System.Collections.Generic;

namespace OrqelithAuth.Modules.Auth.Repository;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AuthDbContext _db;
    private readonly TimeProvider _clock;
    public RefreshTokenRepository(AuthDbContext db, TimeProvider? clock = null)
    {
        _db = db;
        _clock = clock ?? TimeProvider.System;
    }

    // Validacion uniforme: el login original no se extiende mediante refresh/contexto.
    private static bool IsWithinLifetime(RefreshToken r, DateTimeOffset now) =>
        SessionPolicy.IsWithinLifetime(r.InicioSesionUtc, r.UltimaActividadUtc, r.ExpiraUtc, now);

    public Task<RefreshToken?> FindByHashAsync(string hash) =>
        _db.RefreshTokens.Include(x => x.Usuario).SingleOrDefaultAsync(x => x.TokenHash == hash);

    public async Task<RefreshToken?> FindActiveSessionAsync(Guid usuarioId, Guid sesionId)
    {
        var now = _clock.GetUtcNow();
        var r = await _db.RefreshTokens.AsNoTracking().Include(x => x.Usuario)
            .SingleOrDefaultAsync(x => x.UsuarioId == usuarioId && x.SesionId == sesionId &&
                x.RevocadoUtc == null && x.ExpiraUtc > now && x.Usuario.Activo &&
                (x.Usuario.LockoutEnd == null || x.Usuario.LockoutEnd <= now));
        return r is not null && IsWithinLifetime(r, now) ? r : null;
    }

    // Solo se invoca ante eventos reales del usuario; validate, listados y refresh NO actualizan actividad.
    public async Task<bool> TouchSessionAsync(Guid usuarioId, Guid sesionId)
    {
        var now = _clock.GetUtcNow();
        return await _db.RefreshTokens.Where(r => r.UsuarioId == usuarioId && r.SesionId == sesionId &&
                r.RevocadoUtc == null && r.ExpiraUtc > now && r.Usuario.Activo &&
                (r.Usuario.LockoutEnd == null || r.Usuario.LockoutEnd <= now) &&
                r.InicioSesionUtc.HasValue && r.InicioSesionUtc <= now && r.InicioSesionUtc > now - SessionPolicy.AbsoluteLimit &&
                r.UltimaActividadUtc.HasValue && r.UltimaActividadUtc <= now && r.UltimaActividadUtc > now - SessionPolicy.IdleLimit)
            .ExecuteUpdateAsync(x => x.SetProperty(r => r.UltimaActividadUtc, (DateTimeOffset?)now)) == 1;
    }

    // Concurrencia: una sola renovación gana. Se conservan los limites originales en transaccion.
    public async Task<bool> TryRotateAsync(Guid tokenId, RefreshToken replacement)
    {
        await using var tx = _db.Database.CurrentTransaction is null ? await _db.Database.BeginTransactionAsync() : null;
        try
        {
            var now = _clock.GetUtcNow();
            var affected = await _db.RefreshTokens
                .Where(r => r.Id == tokenId && r.RevocadoUtc == null && r.ExpiraUtc > now &&
                    r.Usuario.Activo && r.SesionId == replacement.SesionId && r.SesionId != null &&
                    r.InicioSesionUtc.HasValue && r.InicioSesionUtc <= now && r.InicioSesionUtc > now - SessionPolicy.AbsoluteLimit &&
                    r.UltimaActividadUtc.HasValue && r.UltimaActividadUtc <= now && r.UltimaActividadUtc > now - SessionPolicy.IdleLimit &&
                    (r.Usuario.LockoutEnd == null || r.Usuario.LockoutEnd <= now))
                .ExecuteUpdateAsync(x => x.SetProperty(r => r.RevocadoUtc, (DateTimeOffset?)now));
            if (affected != 1)
            {
                if (tx != null)
                    await tx.RollbackAsync();
                return false;
            }
            var original = await _db.RefreshTokens.AsNoTracking().SingleAsync(r => r.Id == tokenId);
            // El token original ya se marco revocado por esta transaccion; el WHERE anterior valido su vigencia.
            replacement.UsuarioId = original.UsuarioId;
            replacement.SesionId = original.SesionId;
            replacement.InicioSesionUtc = original.InicioSesionUtc;
            replacement.FechaCreacionUtc = original.FechaCreacionUtc; // Fecha del login, no del refresh.
            replacement.MfaVerificadaUtc = original.MfaVerificadaUtc;
            // Una accion de contexto puede actualizar actividad, pero un refresh nunca la adelanta.
            replacement.UltimaActividadUtc = replacement.UltimaActividadUtc.HasValue &&
                replacement.UltimaActividadUtc.Value > original.UltimaActividadUtc
                ? now : original.UltimaActividadUtc;
            replacement.ExpiraUtc = original.InicioSesionUtc!.Value.Add(SessionPolicy.AbsoluteLimit);
            await _db.RefreshTokens.AddAsync(replacement);
            await _db.SaveChangesAsync();
            if (tx != null)
                await tx.CommitAsync();
            return true;
        }
        catch
        {
            if (tx != null)
                await tx.RollbackAsync();
            throw;
        }
    }

    public Task<bool> IsSessionActiveAsync(Guid usuarioId, Guid sesionId, CancellationToken ct = default)
    {
        var now = _clock.GetUtcNow();
        return _db.RefreshTokens.AsNoTracking().AnyAsync(r => r.UsuarioId == usuarioId &&
            r.SesionId == sesionId && r.RevocadoUtc == null && r.ExpiraUtc > now &&
            r.InicioSesionUtc.HasValue && r.InicioSesionUtc <= now && r.InicioSesionUtc > now - SessionPolicy.AbsoluteLimit &&
            r.UltimaActividadUtc.HasValue && r.UltimaActividadUtc <= now && r.UltimaActividadUtc > now - SessionPolicy.IdleLimit &&
            r.Usuario.Activo && (r.Usuario.LockoutEnd == null || r.Usuario.LockoutEnd <= now), ct);
    }

    private IOrderedQueryable<RefreshToken> OrderedSessions(Guid usuarioId, SesionesListRequestDto request)
    {
        var (campo, asc) = ListRules.ValidateSort(request, "fechacreacionutc", "fechaCreacionUtc", "expiraUtc");
        ListRules.Dates(request.DesdeUtc, request.HastaUtc);
        var now = _clock.GetUtcNow();
        var query = _db.RefreshTokens.AsNoTracking().Where(r =>
            r.UsuarioId == usuarioId && r.SesionId != null && r.ContextoId != null && r.RevocadoUtc == null && r.ExpiraUtc > now &&
            r.InicioSesionUtc.HasValue && r.InicioSesionUtc <= now && r.InicioSesionUtc > now - SessionPolicy.AbsoluteLimit &&
            r.UltimaActividadUtc.HasValue && r.UltimaActividadUtc <= now && r.UltimaActividadUtc > now - SessionPolicy.IdleLimit &&
            (!request.SesionId.HasValue || r.SesionId == request.SesionId.Value) &&
            (!request.DesdeUtc.HasValue || r.FechaCreacionUtc >= request.DesdeUtc.Value) &&
            (!request.HastaUtc.HasValue || r.FechaCreacionUtc <= request.HastaUtc.Value));
        var ordered = campo == "expirautc"
            ? (asc ? query.OrderBy(r => r.ExpiraUtc) : query.OrderByDescending(r => r.ExpiraUtc))
            : (asc ? query.OrderBy(r => r.FechaCreacionUtc) : query.OrderByDescending(r => r.FechaCreacionUtc));
        return ordered.ThenBy(r => r.Id);
    }

    public async Task<IReadOnlyList<SesionDto>> GetSessionsAsync(Guid usuarioId, SesionesListRequestDto request, System.Threading.CancellationToken ct) =>
        await OrderedSessions(usuarioId, request).Take(PageBounds.MaximumSize).Select(r => new SesionDto(r.SesionId!.Value, r.FechaCreacionUtc, r.ExpiraUtc)).ToListAsync(ct);

    public async Task<PagedResponseDto<SesionDto>> PageSessionsAsync(Guid usuarioId, SesionesListRequestDto request, System.Threading.CancellationToken ct = default)
    {
        PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var query = OrderedSessions(usuarioId, request);
        var window = OrderedQueryPage.SelectPage(query, request.Pagina, request.TamanoPagina);
        var total = await query.CountAsync(ct);
        var items = await window.Select(r => new SesionDto(r.SesionId!.Value, r.FechaCreacionUtc, r.ExpiraUtc)).ToListAsync(ct);
        return PagedResponseDto<SesionDto>.Create(request.Pagina, request.TamanoPagina, total, items);
    }

    public Task<int> RevokeSessionAsync(Guid usuarioId, Guid sesionId) => RevokeAsync(usuarioId, sesionId);

    public Task<int> RevokeAllSessionsAsync(Guid usuarioId) => RevokeAsync(usuarioId, null);

    private Task<int> RevokeAsync(Guid usuarioId, Guid? sesionId)
    {
        var now = _clock.GetUtcNow();
        var query = _db.RefreshTokens.Where(r => r.UsuarioId == usuarioId && r.RevocadoUtc == null);
        if (sesionId.HasValue)
            query = query.Where(r => r.SesionId == sesionId.Value);
        return query.ExecuteUpdateAsync(x => x.SetProperty(r => r.RevocadoUtc, (DateTimeOffset?)now));
    }

    public async Task AddAsync(RefreshToken token) => await _db.RefreshTokens.AddAsync(token);
    public async Task SaveChangesAsync() => await _db.SaveChangesAsync();
}
