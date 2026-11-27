using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Conciliacion.Dto;
using OrqelithCommon.Exceptions;

namespace OrqelithCobros.Modules.Conciliacion.Services;

public sealed class ConciliacionService(CobrosDbContext db)
{
    public const int MaxMovimientos = 500;

    public async Task<ConciliacionResponseDto> ConsultarAsync(Guid cobroId, CancellationToken ct = default)
    {
        if (db.TenantId is not Guid org || org == Guid.Empty)
            throw new UnauthorizedAppException("Seleccione una organización autorizada.");
        try
        {
            // Una sola lectura consistente. Sin snapshot habilitado en la BD, Serializable
            // impide mezclar estados de transacciones concurrentes. Se limita el trabajo.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var cobro = await db.Cobros.AsNoTracking().SingleOrDefaultAsync(c => c.Id == cobroId, ct)
                ?? throw new NotFoundException("Cobro no encontrado.");
            var pagos = await db.Pagos.AsNoTracking().Where(p => p.CobroId == cobroId)
                .OrderBy(p => p.Id).Take(MaxMovimientos + 1).ToListAsync(ct);
            if (pagos.Count > MaxMovimientos)
                throw new ConflictException("El cobro supera el límite de conciliación interactiva. Requiere revisión administrativa.");
            // Ambos lados conservan los filtros tenant de EF. No consultar otros tenants,
            // ni cargar eventos de otros cobros. Nunca retornar el payload al cliente.
            var eventos = await (from evt in db.OutboxEvents.AsNoTracking()
                                 join pago in db.Pagos.AsNoTracking() on evt.Id equals pago.Id
                                 where pago.CobroId == cobroId
                                 select evt).ToDictionaryAsync(e => e.Id, ct);
            await transaction.CommitAsync(ct);
            return ConciliacionRules.Evaluate(cobro, pagos, eventos);
        }
        catch (SqlException ex) when (ex.Number == 1205 || ex.Number == 1222)
        {
            // Una carrera con un pago no es un hallazgo financiero. Repetir solo la consulta.
            throw new ConflictException("La conciliación coincidió con otra operación. Consulte nuevamente.");
        }
    }
}
