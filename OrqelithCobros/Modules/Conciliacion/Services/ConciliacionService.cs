using System;
using System.Threading;
using System.Threading.Tasks;
using OrqelithCobros.Modules.Conciliacion.Dto;
using OrqelithCobros.Modules.Conciliacion.Repository;

namespace OrqelithCobros.Modules.Conciliacion.Services;

public sealed class ConciliacionService(ConciliacionRepository repository)
{
    public const int MaxMovimientos = 500;

    public async Task<ConciliacionResponseDto> ConsultarAsync(Guid cobroId, CancellationToken ct = default)
    {
        var snapshot = await repository.ReadAsync(cobroId, MaxMovimientos, ct);
        return ConciliacionRules.Evaluate(snapshot.Cobro, snapshot.Pagos, snapshot.Eventos);
    }
}
