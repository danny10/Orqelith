using OrqelithCommon.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Cobros.Dto;
using OrqelithCommon.Dto;
using OrqelithCommon.Auditing;
using OrqelithCommon.Exceptions;

namespace OrqelithCobros.Modules.Cobros.Repository;

public sealed class CobroRepository : ICobroRepository
{
    private readonly CobrosDbContext _db;
    private readonly TimeProvider _clock;
    public CobroRepository(CobrosDbContext db, TimeProvider? clock = null)
    {
        _db = db;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<IReadOnlyList<Cobro>> GetAsync(CobrosListRequestDto request, Guid usuarioId,
        bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var query = BuildOrderedQuery(request, usuarioId, esAdministrador);
        return await query.Take(PageBounds.MaximumSize).ToListAsync(cancellationToken);
    }

    public async Task<(int Total, IReadOnlyList<Cobro> Registros)> PageAsync(
        CobrosListRequestDto request, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var query = BuildOrderedQuery(request, usuarioId, esAdministrador);
        var window = OrderedQueryPage.SelectPage(query, request.Pagina, request.TamanoPagina);
        var total = await query.CountAsync(cancellationToken);
        return (total, await window.ToListAsync(cancellationToken));
    }

    private IOrderedQueryable<Cobro> BuildOrderedQuery(CobrosListRequestDto request, Guid usuarioId, bool esAdministrador)
    {
        var (campo, asc) = ListRules.ValidateSort(request, "fechacreacionutc",
            "fechaCreacionUtc", "fechaVencimiento", "valorTotal", "saldoPendiente", "estado", "nombreCliente");
        ListRules.Amounts(request.ValorMinimo, request.ValorMaximo);
        if (request.VencimientoDesde > request.VencimientoHasta)
            throw new BusinessException("El rango de vencimientos es inválido.");
        var texto = ListRules.Text(request.Texto);
        var query = _db.Cobros.AsNoTracking().Where(c =>
            (!request.Id.HasValue || c.Id == request.Id.Value) &&
            (!request.PersonaId.HasValue || c.PersonaId == request.PersonaId.Value) &&
            (esAdministrador || c.UsuarioId == usuarioId) &&
            (!request.Estado.HasValue || c.Estado == request.Estado.Value) &&
            (!request.TipoCobro.HasValue || c.TipoCobro == request.TipoCobro.Value) &&
            (!request.ValorMinimo.HasValue || c.ValorTotal >= request.ValorMinimo.Value) &&
            (!request.ValorMaximo.HasValue || c.ValorTotal <= request.ValorMaximo.Value) &&
            (!request.VencimientoDesde.HasValue || c.FechaVencimiento >= request.VencimientoDesde.Value) &&
            (!request.VencimientoHasta.HasValue || c.FechaVencimiento <= request.VencimientoHasta.Value));
        if (texto is not null)
            query = query.Where(c => c.Descripcion.Contains(texto) || c.NombreCliente.Contains(texto));
        var ordered = campo switch
        {
            "fechavencimiento" => asc ? query.OrderBy(c => c.FechaVencimiento) : query.OrderByDescending(c => c.FechaVencimiento),
            "valortotal" => asc ? query.OrderBy(c => c.ValorTotal) : query.OrderByDescending(c => c.ValorTotal),
            "saldopendiente" => asc ? query.OrderBy(c => c.SaldoPendiente) : query.OrderByDescending(c => c.SaldoPendiente),
            "estado" => asc ? query.OrderBy(c => c.Estado) : query.OrderByDescending(c => c.Estado),
            "nombrecliente" => asc ? query.OrderBy(c => c.NombreCliente) : query.OrderByDescending(c => c.NombreCliente),
            _ => asc ? query.OrderBy(c => c.FechaCreacionUtc) : query.OrderByDescending(c => c.FechaCreacionUtc)
        };
        return asc ? ordered.ThenBy(c => c.Id) : ordered.ThenByDescending(c => c.Id);
    }

    // La condición de estado y versión impide confirmar una edición después de un pago concurrente.
    public async Task<Cobro?> TryUpdatePendienteAsync(Guid id, Guid usuarioId, byte[] rowVersion,
        string descripcion, DateOnly fechaVencimiento, DateTimeOffset fechaActualizacionUtc, bool esAdministrador)
    {
        var orgId = _db.TenantId ?? throw new UnauthorizedAppException("Seleccione una organización para modificar cobros.");
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var affected = await _db.Cobros
            .Where(c => c.Id == id && (esAdministrador || c.UsuarioId == usuarioId) &&
                        c.Estado == EstadoCobro.Pendiente && c.RowVersion == rowVersion)
            .ExecuteUpdateAsync(set => set
                .SetProperty(c => c.Descripcion, descripcion)
                .SetProperty(c => c.FechaVencimiento, fechaVencimiento)
                .SetProperty(c => c.FechaActualizacionUtc, (DateTimeOffset?)fechaActualizacionUtc));
        if (affected != 1)
            return null;
        _db.AuditoriaOperaciones.Add(AuditRecord.Create(orgId, _db.ActorId, "COBRO", id, "ACTUALIZAR", _clock));
        await _db.SaveChangesAsync();
        var updated = await _db.Cobros.AsNoTracking().SingleAsync(c => c.Id == id &&
            (esAdministrador || c.UsuarioId == usuarioId));
        await transaction.CommitAsync();
        return updated;
    }

    public async Task AddAsync(Cobro cobro) => await _db.Cobros.AddAsync(cobro);
    public Task<int> SaveChangesAsync() => _db.SaveChangesAsync();
}
