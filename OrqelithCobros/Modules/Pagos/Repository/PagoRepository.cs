using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCobros.Modules.Pagos.Dto;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Auditing;
using OrqelithCobros.Modules.Eventos.Entities;

namespace OrqelithCobros.Modules.Pagos.Repository;

public sealed class PagoRepository : IPagoRepository
{
    private readonly CobrosDbContext _db;

    public PagoRepository(CobrosDbContext db) => _db = db;

    public Task<Pago?> GetPorIdempotenciaAsync(Guid usuarioId, string clave) =>
        _db.Pagos.AsNoTracking().FirstOrDefaultAsync(p => p.UsuarioId == usuarioId && p.ClaveIdempotencia == clave);

    public Task<Cobro> ObtenerCobroAutorizadoAsync(Guid cobroId, Guid usuarioId, CancellationToken cancellationToken = default) =>
        ObtenerCobroAutorizadoAsync(cobroId, usuarioId, false, cancellationToken);

    public async Task<Cobro> ObtenerCobroAutorizadoAsync(Guid cobroId, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var cobro = await _db.Cobros.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cobroId, cancellationToken);
        if (cobro is null || (!esAdministrador && cobro.UsuarioId != usuarioId))
            throw new NotFoundException("Cobro no encontrado.");
        return cobro;
    }

    public Task<Pago> RegistrarAsync(Pago pago, bool esPagoTotal, Guid usuarioId) =>
        RegistrarAsync(pago, esPagoTotal, usuarioId, false);

    public async Task<Pago> RegistrarAsync(Pago pago, bool esPagoTotal, Guid usuarioId, bool esAdministrador)
    {
        // La inserción del movimiento y el descuento del saldo se confirman o revierten juntos.
        // Se utiliza una única DbContext y transacción para impedir movimientos sin su descuento.
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        try
        {
            var cobro = await ObtenerCobroAutorizadoAsync(pago.CobroId, usuarioId, esAdministrador);
            if (cobro.Estado == EstadoCobro.Anulado)
                throw new ConflictException("No se pueden recibir pagos de un cobro anulado.");
            if (cobro.Estado == EstadoCobro.Pagado || cobro.SaldoPendiente <= 0)
                throw new ConflictException("El cobro ya está completamente pagado.");
            if (cobro.Estado != EstadoCobro.Pendiente && cobro.Estado != EstadoCobro.Parcial)
                throw new ConflictException("El cobro no permite registrar pagos.");
            if (pago.Monto > cobro.SaldoPendiente)
                throw new ConflictException("El monto supera el saldo pendiente.");
            if (esPagoTotal && pago.Monto != cobro.SaldoPendiente)
                throw new ConflictException("El pago total debe coincidir con el saldo pendiente actual.");
            if (!esPagoTotal && pago.Monto >= cobro.SaldoPendiente)
                throw new ConflictException("El abono debe ser menor al saldo pendiente. Para liquidar, utilice pagos.");

            pago.SaldoAnterior = cobro.SaldoPendiente;
            pago.SaldoPosterior = cobro.SaldoPendiente - pago.Monto;
            pago.TipoMovimiento = esPagoTotal ? TipoMovimientoPago.PagoTotal : TipoMovimientoPago.Abono;

            // El índice único (USUARIO_ID, CLAVE_IDEMPOTENCIA) impide duplicados concurrentes.
            await _db.Pagos.AddAsync(pago);
            await _db.SaveChangesAsync();

            // UPDATE condicionado: si otro proceso cambió el saldo, no se descuenta ni se confirma.
            // ExecuteUpdate evita la pérdida de actualizaciones en concurrencia.
            var nuevoEstado = esPagoTotal ? EstadoCobro.Pagado : EstadoCobro.Parcial;
            DateTimeOffset? actualizadoUtc = DateTimeOffset.UtcNow;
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

            // El UPDATE condicionado evita la concurrencia; su auditoría se guarda
            // dentro de la misma transacción y no registra información bancaria sensible.
            _db.AuditoriaOperaciones.Add(new AuditRecord
            {
                OrganizacionId = _db.TenantId ?? throw new UnauthorizedAppException("Falta organización del pago."),
                ActorId = _db.ActorId,
                TipoRegistro = "COBRO",
                RegistroId = cobro.Id,
                Operacion = "PAGO_APLICADO"
            });
            // El evento y la auditoría se guardan antes del COMMIT del pago.
            // Si falla el Outbox, también se revierte el descuento y el movimiento.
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
        var total = await consulta.CountAsync(cancellationToken);
        var ordered = campo switch
        {
            "monto" => asc ? consulta.OrderBy(p => p.Monto) : consulta.OrderByDescending(p => p.Monto),
            "metodopago" => asc ? consulta.OrderBy(p => p.MetodoPago) : consulta.OrderByDescending(p => p.MetodoPago),
            _ => asc ? consulta.OrderBy(p => p.FechaCreacionUtc) : consulta.OrderByDescending(p => p.FechaCreacionUtc)
        };
        var registros = await (asc ? ordered.ThenBy(p => p.Id) : ordered.ThenByDescending(p => p.Id))
            .Skip((request.Pagina - 1) * request.TamanoPagina)
            .Take(request.TamanoPagina).ToListAsync(cancellationToken);
        return (total, registros);
    }
}
