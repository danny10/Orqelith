using System.Threading;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Storage;
using OrqelithAuth.Modules.Organizaciones.Entities;

namespace OrqelithAuth.Modules.Auth.Repository;

public sealed record MembershipState(bool Activa, bool OrganizacionActiva);

public interface IAuthRepository
{
    Task<IDbContextTransaction> BeginAsync();
    Task LockAccountAsync(string email);
    Task RecordRecoveryCodeUseAsync(Guid userId, string trace);
    Task LockRefreshAsync(string hash);
    Task<List<MembershipState>> MembershipStatesAsync(Guid id);
    Task<bool> UserActiveAsync(Guid id, CancellationToken ct = default);
    Task<bool> HasMembershipAsync(Guid id, CancellationToken ct = default);
    Task<bool> HasRoleAsync(Guid id, CancellationToken ct = default);
    Task<bool> HasActiveMembershipAsync(Guid id, CancellationToken ct = default);
    Task<string?> OrganizationNameAsync(Guid org);
    Task<bool> OrganizationActiveAsync(Guid org, CancellationToken ct = default);
    Task<List<Membresia>> ActiveMembershipsAsync(Guid id, CancellationToken ct = default);
    Task<bool> StoredClaimsAsync(Guid userId, Guid sessionId, Guid? orgId, DateTimeOffset? mfaTs, Guid? contextId, CancellationToken ct = default);
}
