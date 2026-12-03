using System.Threading;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Auditoria.Entities;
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


namespace OrqelithAuth.Modules.Auth.Repository;

public sealed class AuthRepository(AuthDbContext db, TimeProvider? clock = null) : IAuthRepository
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public Task<IDbContextTransaction> BeginAsync() => db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
    public Task LockAccountAsync(string email) => AccountSecurityLock.AcquireAsync(db, email);
    public async Task RecordRecoveryCodeUseAsync(Guid userId, string trace)
    {
        db.EventosAuditoria.Add(new AuditEvent
        {
            ActorId = userId,
            Accion = "MFA_RECOVERY_CODE_USED",
            CreadaUtc = _clock.GetUtcNow(),
            TransactionId = trace
        });
        await db.SaveChangesAsync();
    }
    public async Task LockRefreshAsync(string hash)
    {
            var resource = "Orqelith.Refresh." + hash;
            await db.Database.ExecuteSqlInterpolatedAsync($@"
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
                IF @result < 0 THROW 51002, 'Refresh security lock unavailable.', 1;");
    }
    public Task<List<MembershipState>> MembershipStatesAsync(Guid id) => db.Membresias.AsNoTracking().Where(m => m.UsuarioId == id).Select(m => new MembershipState(m.Activa, m.Organizacion.Activa)).ToListAsync();
    public Task<bool> UserActiveAsync(Guid id, CancellationToken ct = default) => db.Users.AnyAsync(u => u.Id == id && u.Activo, ct);
    public Task<bool> HasMembershipAsync(Guid id, CancellationToken ct = default) => db.Membresias.AnyAsync(m => m.UsuarioId == id, ct);
    public Task<bool> HasRoleAsync(Guid id, CancellationToken ct = default) => db.UserRoles.AnyAsync(r => r.UserId == id, ct);
    public Task<bool> HasActiveMembershipAsync(Guid id, CancellationToken ct = default) => db.Membresias.AnyAsync(m => m.UsuarioId == id && m.Activa && m.Organizacion.Activa, ct);
    public Task<string?> OrganizationNameAsync(Guid org) => db.Organizaciones.Where(o => o.Id == org).Select(o => o.Nombre).SingleOrDefaultAsync();
    public Task<bool> OrganizationActiveAsync(Guid org, CancellationToken ct = default) => db.Organizaciones.AnyAsync(o => o.Id == org && o.Activa, ct);
    public Task<List<Membresia>> ActiveMembershipsAsync(Guid id, CancellationToken ct = default) => db.Membresias.AsNoTracking().Include(m => m.Organizacion).Where(m => m.UsuarioId == id && m.Activa && m.Organizacion.Activa).ToListAsync(ct);
    public Task<bool> StoredClaimsAsync(Guid userId, Guid sessionId, Guid? orgId, DateTimeOffset? mfaTs, Guid? contextId, CancellationToken ct = default)
    {
        var now = _clock.GetUtcNow();
        return db.RefreshTokens.AsNoTracking().AnyAsync(r =>
            r.UsuarioId == userId && r.SesionId == sessionId && r.RevocadoUtc == null &&
            r.ExpiraUtc > now && r.OrganizacionId == orgId &&
            r.InicioSesionUtc.HasValue && r.InicioSesionUtc > now - SessionPolicy.AbsoluteLimit &&
            r.UltimaActividadUtc.HasValue && r.UltimaActividadUtc > now - SessionPolicy.IdleLimit &&
            r.MfaVerificadaUtc == mfaTs && r.ContextoId == contextId, ct);
    }
}
