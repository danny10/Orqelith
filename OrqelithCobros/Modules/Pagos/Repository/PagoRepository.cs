using OrqelithCommon.Helpers;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCobros.Modules.Pagos.Dto;
using OrqelithCobros.Modules.Pagos.Rules;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Auditing;
using OrqelithCobros.Modules.Eventos.Entities;

namespace OrqelithCobros.Modules.Pagos.Repository;

public sealed class PagoRepository : IPagoRepository
{
    private readonly CobrosDbContext _db;
    private readonly TimeProvider _clock;
    public PagoRepository(CobrosDbContext db, TimeProvider? clock = null)
    {
        _db = db;
        _clock = clock ?? TimeProvider.System;
    }

    public Task<Pago?> GetPorIdempotenciaAsync(Guid usuarioId, string clave) =>
        _db.Pagos.AsNoTracking().FirstOrDefaultAsync(p => p.UsuarioId == usuarioId && p.ClaveIdempotencia == clave);

    public async Task<Cobro> ObtenerCobroAutorizadoAsync(Guid cobroId, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var cobro = await _db.Cobros.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cobroId &&
            (esAdministrador || c.UsuarioId == usuarioId), cancellationToken);
        return cobro ?? throw new NotFoundException("Cobro no encontrado.");
    }

    public async Task<Pago> RegistrarAsync(Pago pago, bool esPagoTotal, Guid usuarioId, bool esAdministrador)
    {
        // Movimiento, descuento, auditoría y Outbox se confirman o revierten juntos.
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        try
        {
            var cobro = await ObtenerCobroAutorizadoAsync(pago.CobroId, usuarioId, esAdministrador);
            PagoRules.ValidateBalance(cobro, pago.Monto, esPagoTotal);

            pago.SaldoAnterior = cobro.SaldoPendiente;
            pago.SaldoPosterior = cobro.SaldoPendiente - pago.Monto;
            pago.TipoMovimiento = esPagoTotal ? TipoMovimientoPago.PagoTotal : TipoMovimientoPago.Abono;

            await _db.Pagos.AddAsync(pago);
            try
            {
                await _db.SaveChangesAsync();
                await UpdateBalanceAsync(pago, esPagoTotal, usuarioId, esAdministrador);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && SqlServerErrorCodes.IsConstraintViolation(sql.Number))
            {
                throw new ConflictException("El movimiento no cumple las restricciones de integridad de datos.");
            }
            catch (SqlException ex) when (SqlServerErrorCodes.IsConstraintViolation(ex.Number))
            {
                throw new ConflictException("El saldo no cumple las restricciones de integridad de datos.");
            }

            _db.AuditoriaOperaciones.Add(AuditRecord.Create(
                _db.TenantId ?? throw new UnauthorizedAppException("Falta organización del pago."),
                _db.ActorId, "COBRO", cobro.Id, "PAGO_APLICADO", _clock));
            _db.OutboxEvents.Add(OutboxEvent.FromPayment(pago,
                _db.TenantId ?? throw new UnauthorizedAppException("Falta organización del pago."), cobro.Moneda));
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            return pago;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task UpdateBalanceAsync(Pago pago, bool esPagoTotal, Guid usuarioId, bool esAdministrador)
    {
        var nuevoEstado = esPagoTotal ? EstadoCobro.Pagado : EstadoCobro.Parcial;
        DateTimeOffset? actualizadoUtc = _clock.GetUtcNow();
        var actualizados = await _db.Cobros
            .Where(c => c.Id == pago.CobroId &&
                        c.SaldoPendiente == pago.SaldoAnterior &&
                        (esAdministrador || c.UsuarioId == usuarioId) &&
                        (c.Estado == EstadoCobro.Pendiente || c.Estado == EstadoCobro.Parcial))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.SaldoPendiente, pago.SaldoPosterior)
                .SetProperty(c => c.Estado, nuevoEstado)
                .SetProperty(c => c.FechaActualizacionUtc, actualizadoUtc));

        if (actualizados != 1)
            throw new ConflictException("El saldo cambió por otra operación. Consulte el saldo y vuelva a intentarlo con una clave nueva.");
    }

    public async Task<(int Total, IReadOnlyList<Pago> Registros)> ObtenerHistorialAsync(
        Guid cobroId, MovimientosListRequestDto request, CancellationToken cancellationToken = default)
    {
        var (campo, asc) = ListRules.Validate(request, "fechacreacionutc", "fechaCreacionUtc", "monto", "metodoPago");
        ListRules.Amounts(request.MontoMinimo, request.MontoMaximo);
        ListRules.Dates(request.DesdeUtc, request.HastaUtc);
        var metodo = ListRules.Text(request.MetodoPago, 30);
        var consulta = _db.Pagos.AsNoTracking().Where(p => p.CobroId == cobroId &&
            (!request.TipoMovimiento.HasValue || p.TipoMovimiento == request.TipoMovimiento.Value) &&
            (!request.MontoMinimo.HasValue || p.Monto >= request.MontoMinimo.Value) &&
            (!request.MontoMaximo.HasValue || p.Monto <= request.MontoMaximo.Value) &&
            (!request.DesdeUtc.HasValue || p.FechaCreacionUtc >= request.DesdeUtc.Value) &&
            (!request.HastaUtc.HasValue || p.FechaCreacionUtc <= request.HastaUtc.Value));
        if (metodo is not null)
            consulta = consulta.Where(p => p.MetodoPago.Contains(metodo));
        var ordered = campo switch
        {
            "monto" => asc ? consulta.OrderBy(p => p.Monto) : consulta.OrderByDescending(p => p.Monto),
            "metodopago" => asc ? consulta.OrderBy(p => p.MetodoPago) : consulta.OrderByDescending(p => p.MetodoPago),
            _ => asc ? consulta.OrderBy(p => p.FechaCreacionUtc) : consulta.OrderByDescending(p => p.FechaCreacionUtc)
        };
        var query = asc ? ordered.ThenBy(p => p.Id) : ordered.ThenByDescending(p => p.Id);
        var window = OrderedQueryPage.SelectPage(query, request.Pagina, request.TamanoPagina);
        var total = await query.CountAsync(cancellationToken);
        return (total, await window.ToListAsync(cancellationToken));
    }
}
