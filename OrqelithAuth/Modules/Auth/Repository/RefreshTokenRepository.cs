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
    private readonly AuthDbContext _db;
    public RefreshTokenRepository(AuthDbContext db) => _db = db;

    public Task<RefreshToken?> FindByHashAsync(string hash) =>
        _db.RefreshTokens.Include(x => x.Usuario).SingleOrDefaultAsync(x => x.TokenHash == hash);

    // Concurrencia: solo una renovación puede cambiar REVOCADO_UTC de NULL a un valor.
    // La revocación y el nuevo refresh se confirman en una misma transacción.
    public async Task<bool> TryRotateAsync(Guid tokenId, RefreshToken replacement)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var now = DateTimeOffset.UtcNow;
            var affected = await _db.RefreshTokens
                .Where(r => r.Id == tokenId && r.RevocadoUtc == null && r.ExpiraUtc > now && r.Usuario.Activo && r.SesionId == replacement.SesionId && r.SesionId != null &&
                            (r.Usuario.LockoutEnd == null || r.Usuario.LockoutEnd <= now))
                .ExecuteUpdateAsync(x => x.SetProperty(r => r.RevocadoUtc, (DateTimeOffset?)now));
            if (affected != 1)
            {
                await tx.RollbackAsync();
                return false;
            }
            await _db.RefreshTokens.AddAsync(replacement);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // Auth es la fuente de verdad: el cierre de sesión invalida también el JWT de acceso.
    public Task<bool> IsSessionActiveAsync(Guid usuarioId, Guid sesionId)
    {
        var now = DateTimeOffset.UtcNow;
        return _db.RefreshTokens.AsNoTracking().AnyAsync(r => r.UsuarioId == usuarioId &&
            r.SesionId == sesionId && r.RevocadoUtc == null && r.ExpiraUtc > now &&
            r.Usuario.Activo && (r.Usuario.LockoutEnd == null || r.Usuario.LockoutEnd <= now));
    }

    public async Task<IReadOnlyList<SesionDto>> ListSessionsAsync(Guid usuarioId)
    {
        var now = DateTimeOffset.UtcNow;
        var active = await _db.RefreshTokens.AsNoTracking()
            .Where(r => r.UsuarioId == usuarioId && r.SesionId != null &&
                        r.RevocadoUtc == null && r.ExpiraUtc > now)
            .OrderByDescending(r => r.FechaCreacionUtc).Take(200)
            .Select(r => new { r.SesionId, r.FechaCreacionUtc, r.ExpiraUtc }).ToListAsync();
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
            r.UsuarioId == usuarioId && r.SesionId != null &&
            r.RevocadoUtc == null && r.ExpiraUtc > now &&
            (!request.DesdeUtc.HasValue || r.FechaCreacionUtc >= request.DesdeUtc.Value) &&
            (!request.HastaUtc.HasValue || r.FechaCreacionUtc <= request.HastaUtc.Value));
        // Tokens rotados are revoked: one active refresh per logical session.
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
