using System;
using System.Threading;
using System.Threading.Tasks;

namespace OrqelithCommon.Realtime;

/// <summary>Resolves ownership from the committed resource within the publisher's authorized tenant.</summary>
public interface IRealtimeResourceOwner
{
    Task<Guid?> FindOwnerAsync(Guid organizationId, Guid resourceId, CancellationToken cancellationToken);
}
