using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OrqelithCobros.Modules.Cobros.Dto;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Realtime;
using OrqelithCommon.Security;

namespace OrqelithCobros.Modules.Cobros.Services;

public sealed class CobroRealtimeResourceOwner(ICobroService service, ITenantScope tenant) : IRealtimeResourceOwner
{
    public async Task<Guid?> FindOwnerAsync(Guid organizationId, Guid resourceId, CancellationToken cancellationToken)
    {
        if (organizationId == Guid.Empty || resourceId == Guid.Empty || tenant.OrganizationId != organizationId ||
            tenant.ActorId is not Guid actor || actor == Guid.Empty)
            return null;
        try
        {
            // Internal lookup only: the tenant-filtered Cobros service is reused. Do not expose its DTO to listeners.
            var rows = await service.GetAsync(new CobrosListRequestDto { Id = resourceId }, actor,
                esAdministrador: true, cancellationToken: cancellationToken);
            return rows.SingleOrDefault()?.UsuarioId;
        }
        catch (NotFoundException)
        {
            return null;
        }
    }
}
