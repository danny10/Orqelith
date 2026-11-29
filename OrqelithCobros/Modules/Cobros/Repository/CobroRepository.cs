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
    public CobroRepository(CobrosDbContext db) => _db = db;

    public Task<Cobro?> GetByIdAsync(Guid id, Guid usuarioId, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, usuarioId, false, cancellationToken);

    public Task<Cobro?> GetByIdAsync(Guid id, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        _db.Cobros.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id &&
            (esAdministrador || c.UsuarioId == usuarioId), cancellationToken);

    public Task<IReadOnlyList<Cobro>> GetByPersonaAsync(Guid personaId, Guid usuarioId, CancellationToken cancellationToken = default) =>
        GetByPersonaAsync(personaId, usuarioId, false, cancellationToken);

    public async Task<IReadOnlyList<Cobro>> GetByPersonaAsync(Guid personaId, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        await _db.Cobros.AsNoTracking()
            .Where(c => c.PersonaId == personaId && (esAdministrador || c.UsuarioId == usuarioId))
            .OrderByDescending(c => c.FechaCreacionUtc).Take(100).ToListAsync(cancellationToken);

    public async Task<(int Total, IReadOnlyList<Cobro> Registros)> PageByPersonaAsync(
        CobrosListRequestDto request, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var (campo, asc) = ListRules.Validate(request, "fechacreacionutc",
            "fechaCreacionUtc", "fechaVencimiento", "valorTotal", "saldoPendiente", "estado", "nombreCliente");
        ListRules.Amounts(request.ValorMinimo, request.ValorMaximo);
        if (request.VencimientoDesde > request.VencimientoHasta)
            throw new BusinessException("El rango de vencimientos es inválido.");
        var texto = ListRules.Text(request.Texto);
        var query = _db.Cobros.AsNoTracking().Where(c =>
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
        var total = await query.CountAsync(cancellationToken);
        var ordered = campo switch
        {
            "fechavencimiento" => asc ? query.OrderBy(c => c.FechaVencimiento) : query.OrderByDescending(c => c.FechaVencimiento),
            "valortotal" => asc ? query.OrderBy(c => c.ValorTotal) : query.OrderByDescending(c => c.ValorTotal),
            "saldopendiente" => asc ? query.OrderBy(c => c.SaldoPendiente) : query.OrderByDescending(c => c.SaldoPendiente),
            "estado" => asc ? query.OrderBy(c => c.Estado) : query.OrderByDescending(c => c.Estado),
            "nombrecliente" => asc ? query.OrderBy(c => c.NombreCliente) : query.OrderByDescending(c => c.NombreCliente),
            _ => asc ? query.OrderBy(c => c.FechaCreacionUtc) : query.OrderByDescending(c => c.FechaCreacionUtc)
        };
        var items = await (asc ? ordered.ThenBy(c => c.Id) : ordered.ThenByDescending(c => c.Id))
            .Skip((request.Pagina - 1) * request.TamanoPagina).Take(request.TamanoPagina).ToListAsync(cancellationToken);
        return (total, items);
    }

    // Evita que una edición iniciada como Pendiente se confirme tras un pago concurrente.
    public Task<Cobro?> TryUpdatePendienteAsync(Guid id, Guid usuarioId, byte[] rowVersion, string descripcion, DateOnly fechaVencimiento, DateTimeOffset fechaActualizacionUtc) =>
        TryUpdatePendienteAsync(id, usuarioId, rowVersion, descripcion, fechaVencimiento, fechaActualizacionUtc, false);

    public async Task<Cobro?> TryUpdatePendienteAsync(Guid id, Guid usuarioId, byte[] rowVersion, string descripcion, DateOnly fechaVencimiento, DateTimeOffset fechaActualizacionUtc, bool esAdministrador)
    {
        // La escritura y la auditoría se confirman en la misma transacción.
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
        _db.AuditoriaOperaciones.Add(new AuditRecord
        {
            OrganizacionId = orgId,
            ActorId = _db.ActorId,
            TipoRegistro = "COBRO",
            RegistroId = id,
            Operacion = "ACTUALIZAR"
        });
        await _db.SaveChangesAsync();
        var updated = await _db.Cobros.AsNoTracking().SingleAsync(c => c.Id == id &&
            (esAdministrador || c.UsuarioId == usuarioId));
        await transaction.CommitAsync();
        return updated;
    }

    public async Task AddAsync(Cobro cobro) => await _db.Cobros.AddAsync(cobro);
    public async Task SaveChangesAsync() => await _db.SaveChangesAsync();
}
