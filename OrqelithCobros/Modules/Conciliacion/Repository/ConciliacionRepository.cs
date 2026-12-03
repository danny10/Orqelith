using OrqelithCommon.Helpers;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCobros.Modules.Eventos.Entities;
using OrqelithCommon.Exceptions;

namespace OrqelithCobros.Modules.Conciliacion.Repository;

public sealed class ConciliacionRepository(CobrosDbContext db)
{
    public async Task<(Cobro Cobro, IReadOnlyList<Pago> Pagos, IReadOnlyDictionary<Guid, OutboxEvent> Eventos)>
        ReadAsync(Guid cobroId, int maxMovimientos, CancellationToken ct = default)
    {
        if (db.TenantId is not Guid org || org == Guid.Empty)
            throw new UnauthorizedAppException("Seleccione una organización autorizada.");
        try
        {
            // Lectura consistente de cobro, movimientos y eventos con los filtros tenant activos.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var cobro = await db.Cobros.AsNoTracking().SingleOrDefaultAsync(c => c.Id == cobroId, ct)
                ?? throw new NotFoundException("Cobro no encontrado.");
            var pagos = await db.Pagos.AsNoTracking().Where(p => p.CobroId == cobroId)
                .OrderBy(p => p.Id).Take(maxMovimientos + 1).ToListAsync(ct);
            if (pagos.Count > maxMovimientos)
                throw new ConflictException("El cobro supera el límite de conciliación interactiva. Requiere revisión administrativa.");
            var eventos = await (from evt in db.OutboxEvents.AsNoTracking()
                                 join pago in db.Pagos.AsNoTracking() on evt.Id equals pago.Id
                                 where pago.CobroId == cobroId
                                 select evt).ToDictionaryAsync(e => e.Id, ct);
            await transaction.CommitAsync(ct);
            return (cobro, pagos, eventos);
        }
        catch (SqlException ex) when (SqlServerErrorCodes.IsDeadlock(ex.Number) || ex.Number == 1222)
        {
            throw new ConflictException("La conciliación coincidió con otra operación. Consulte nuevamente.");
        }
    }
}
