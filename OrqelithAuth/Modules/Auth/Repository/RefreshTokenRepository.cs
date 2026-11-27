using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Entities;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithCommon.Dto;
using System.Collections.Generic;

namespace OrqelithAuth.Modules.Auth.Repository;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan AbsoluteLimit = TimeSpan.FromHours(8);
    private readonly AuthDbContext _db;
    public RefreshTokenRepository(AuthDbContext db) => _db = db;

    // Validacion uniforme: el login original no se extiende mediante refresh/contexto.
    private static bool IsWithinLifetime(RefreshToken r, DateTimeOffset now) =>
        r.InicioSesionUtc.HasValue && r.UltimaActividadUtc.HasValue &&
        r.InicioSesionUtc.Value <= now && r.InicioSesionUtc.Value > now - AbsoluteLimit &&
        r.UltimaActividadUtc.Value <= now && r.UltimaActividadUtc.Value > now - IdleLimit &&
        r.ExpiraUtc > now;

    public Task<RefreshToken?> FindByHashAsync(string hash) =>
        _db.RefreshTokens.Include(x => x.Usuario).SingleOrDefaultAsync(x => x.TokenHash == hash);

    public async Task<RefreshToken?> FindActiveSessionAsync(Guid usuarioId, Guid sesionId)
    {
        var now = DateTimeOffset.UtcNow;
        var r = await _db.RefreshTokens.AsNoTracking().Include(x => x.Usuario)
            .SingleOrDefaultAsync(x => x.UsuarioId == usuarioId && x.SesionId == sesionId &&
                x.RevocadoUtc == null && x.ExpiraUtc > now && x.Usuario.Activo &&
                (x.Usuario.LockoutEnd == null || x.Usuario.LockoutEnd <= now));
        return r is not null && IsWithinLifetime(r, now) ? r : null;
    }

    // Solo se invoca ante eventos reales del usuario; validate, listados y refresh NO actualizan actividad.
    public async Task<bool> TouchSessionAsync(Guid usuarioId, Guid sesionId)
    {
        var now = DateTimeOffset.UtcNow;
        return await _db.RefreshTokens.Where(r => r.UsuarioId == usuarioId && r.SesionId == sesionId &&
                r.RevocadoUtc == null && r.ExpiraUtc > now && r.Usuario.Activo &&
                (r.Usuario.LockoutEnd == null || r.Usuario.LockoutEnd <= now) &&
                r.InicioSesionUtc.HasValue && r.InicioSesionUtc <= now && r.InicioSesionUtc > now - AbsoluteLimit &&
                r.UltimaActividadUtc.HasValue && r.UltimaActividadUtc <= now && r.UltimaActividadUtc > now - IdleLimit)
            .ExecuteUpdateAsync(x => x.SetProperty(r => r.UltimaActividadUtc, (DateTimeOffset?)now)) == 1;
    }

    // Concurrencia: una sola renovación gana. Se conservan los limites originales en transaccion.
    public async Task<bool> TryRotateAsync(Guid tokenId, RefreshToken replacement)
    {
        await using var tx = _db.Database.CurrentTransaction is null ? await _db.Database.BeginTransactionAsync() : null;
        try
        {
            var now = DateTimeOffset.UtcNow;
            var affected = await _db.RefreshTokens
                .Where(r => r.Id == tokenId && r.RevocadoUtc == null && r.ExpiraUtc > now &&
                    r.Usuario.Activo && r.SesionId == replacement.SesionId && r.SesionId != null &&
                    r.InicioSesionUtc.HasValue && r.InicioSesionUtc <= now && r.InicioSesionUtc > now - AbsoluteLimit &&
                    r.UltimaActividadUtc.HasValue && r.UltimaActividadUtc <= now && r.UltimaActividadUtc > now - IdleLimit &&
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
            replacement.ExpiraUtc = original.InicioSesionUtc!.Value.Add(AbsoluteLimit);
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

    public Task<bool> IsSessionActiveAsync(Guid usuarioId, Guid sesionId)
    {
        var now = DateTimeOffset.UtcNow;
        return _db.RefreshTokens.AsNoTracking().AnyAsync(r => r.UsuarioId == usuarioId &&
            r.SesionId == sesionId && r.RevocadoUtc == null && r.ExpiraUtc > now &&
            r.InicioSesionUtc.HasValue && r.InicioSesionUtc <= now && r.InicioSesionUtc > now - AbsoluteLimit &&
            r.UltimaActividadUtc.HasValue && r.UltimaActividadUtc <= now && r.UltimaActividadUtc > now - IdleLimit &&
            r.Usuario.Activo && (r.Usuario.LockoutEnd == null || r.Usuario.LockoutEnd <= now));
    }

    public async Task<IReadOnlyList<SesionDto>> ListSessionsAsync(Guid usuarioId)
    {
        var now = DateTimeOffset.UtcNow;
        var active = await _db.RefreshTokens.AsNoTracking()
            .Where(r => r.UsuarioId == usuarioId && r.SesionId != null && r.ContextoId != null && r.RevocadoUtc == null &&
                r.ExpiraUtc > now && r.InicioSesionUtc.HasValue && r.InicioSesionUtc <= now &&
                r.InicioSesionUtc > now - AbsoluteLimit && r.UltimaActividadUtc.HasValue &&
                r.UltimaActividadUtc <= now && r.UltimaActividadUtc > now - IdleLimit)
            .OrderByDescending(r => r.FechaCreacionUtc).Take(200)
            .Select(r => new
            {
                r.SesionId,
                r.FechaCreacionUtc,
                r.ExpiraUtc
            }).ToListAsync();
        return active.Where(r => r.SesionId.HasValue)
            .Select(r => new SesionDto(r.SesionId!.Value, r.FechaCreacionUtc, r.ExpiraUtc)).ToArray();
    }

    public async Task<PagedResponseDto<SesionDto>> PageSessionsAsync(Guid usuarioId,
        SesionesListRequestDto request)
    {
        var (campo, asc) = ListRules.Validate(request, "fechacreacionutc", "fechaCreacionUtc", "expiraUtc");
        ListRules.Dates(request.DesdeUtc, request.HastaUtc);
        var now = DateTimeOffset.UtcNow;
        var query = _db.RefreshTokens.AsNoTracking().Where(r =>
            r.UsuarioId == usuarioId && r.SesionId != null && r.ContextoId != null && r.RevocadoUtc == null && r.ExpiraUtc > now &&
            r.InicioSesionUtc.HasValue && r.InicioSesionUtc <= now && r.InicioSesionUtc > now - AbsoluteLimit &&
            r.UltimaActividadUtc.HasValue && r.UltimaActividadUtc <= now && r.UltimaActividadUtc > now - IdleLimit &&
            (!request.DesdeUtc.HasValue || r.FechaCreacionUtc >= request.DesdeUtc.Value) &&
            (!request.HastaUtc.HasValue || r.FechaCreacionUtc <= request.HastaUtc.Value));
        var total = await query.CountAsync();
        var ordered = campo == "expirautc"
            ? (asc ? query.OrderBy(r => r.ExpiraUtc) : query.OrderByDescending(r => r.ExpiraUtc))
            : (asc ? query.OrderBy(r => r.FechaCreacionUtc) : query.OrderByDescending(r => r.FechaCreacionUtc));
        var items = await ordered.ThenBy(r => r.Id).Skip((request.Pagina - 1) * request.TamanoPagina)
            .Take(request.TamanoPagina)
            .Select(r => new SesionDto(r.SesionId!.Value, r.FechaCreacionUtc, r.ExpiraUtc)).ToListAsync();
        return PagedResponseDto<SesionDto>.Create(request.Pagina, request.TamanoPagina, total, items);
    }

    public Task<int> RevokeSessionAsync(Guid usuarioId, Guid sesionId) =>
        _db.RefreshTokens.Where(r => r.UsuarioId == usuarioId && r.SesionId == sesionId && r.RevocadoUtc == null)
            .ExecuteUpdateAsync(x => x.SetProperty(r => r.RevocadoUtc, (DateTimeOffset?)DateTimeOffset.UtcNow));

    public Task<int> RevokeAllSessionsAsync(Guid usuarioId) =>
        _db.RefreshTokens.Where(r => r.UsuarioId == usuarioId && r.RevocadoUtc == null)
            .ExecuteUpdateAsync(x => x.SetProperty(r => r.RevocadoUtc, (DateTimeOffset?)DateTimeOffset.UtcNow));

    public async Task AddAsync(RefreshToken token) => await _db.RefreshTokens.AddAsync(token);
    public async Task SaveChangesAsync() => await _db.SaveChangesAsync();
}
