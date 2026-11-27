using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Conciliacion.Dto;
using OrqelithCobros.Modules.Eventos.Entities;
using OrqelithCobros.Modules.Pagos.Entities;

namespace OrqelithCobros.Modules.Conciliacion.Services;

public static class ConciliacionRules
{
    public static ConciliacionResponseDto Evaluate(Cobro cobro, IReadOnlyList<Pago> pagos,
        IReadOnlyDictionary<Guid, OutboxEvent> eventos)
    {
        var findings = new List<HallazgoConciliacionDto>();
        var libroConsistente = true;
        var eventosValidos = true;
        var pendientes = 0;
        var publicados = 0;
        var sinRegistro = 0;
        void Libro(string codigo, Guid? pagoId = null)
        {
            libroConsistente = false;
            findings.Add(new(codigo, pagoId));
        }
        void Evento(string codigo, Guid pagoId)
        {
            eventosValidos = false;
            findings.Add(new(codigo, pagoId));
        }
        if (cobro.ValorTotal <= 0 || cobro.SaldoPendiente < 0 || cobro.SaldoPendiente > cobro.ValorTotal)
            Libro("COBRO_IMPORTES_INVALIDOS");

        // El saldo anterior, no la hora de creación del objeto, determina el orden del libro:
        // bajo concurrencia una solicitud iniciada antes puede confirmar después.
        var saldo = cobro.ValorTotal;
        var total = 0m;
        foreach (var pago in pagos.OrderByDescending(p => p.SaldoAnterior).ThenBy(p => p.Id))
        {
            total += pago.Monto;
            if (pago.CobroId != cobro.Id || pago.OrganizacionId != cobro.OrganizacionId)
                Libro("MOVIMIENTO_CONTEXTO_INVALIDO", pago.Id);
            if (pago.Monto <= 0 || pago.SaldoAnterior <= 0 || pago.SaldoPosterior < 0 ||
                pago.SaldoAnterior - pago.Monto != pago.SaldoPosterior)
                Libro("MOVIMIENTO_IMPORTES_INVALIDOS", pago.Id);
            if (pago.SaldoAnterior != saldo)
                Libro("CADENA_SALDOS_DISCONTINUA", pago.Id);
            if ((pago.TipoMovimiento == TipoMovimientoPago.PagoTotal && pago.SaldoPosterior != 0) ||
                (pago.TipoMovimiento == TipoMovimientoPago.Abono && pago.SaldoPosterior <= 0) ||
                (pago.TipoMovimiento != TipoMovimientoPago.PagoTotal && pago.TipoMovimiento != TipoMovimientoPago.Abono))
                Libro("MOVIMIENTO_TIPO_INVALIDO", pago.Id);
            saldo = pago.SaldoPosterior;

            if (!eventos.TryGetValue(pago.Id, out var evt))
            {
                // Sin fecha de corte verificable, un pago histórico puede carecer legítimamente de evento.
                // No es prueba de corrupción y no autoriza reconstruir/publicar un evento.
                sinRegistro++;
                findings.Add(new("EVENTO_AUSENTE_ORIGEN_NO_DETERMINADO", pago.Id));
                continue;
            }
            if (evt.PublicadoUtc.HasValue)
            {
                publicados++;
                // En esta fase no hay publicador registrado: una marca no acredita entrega.
                findings.Add(new("EVENTO_PUBLICACION_NO_VERIFICADA", pago.Id));
                if (evt.PublicadoUtc.Value < evt.OcurridoUtc)
                    Evento("EVENTO_FECHA_PUBLICACION_INVALIDA", pago.Id);
            }
            else
                pendientes++;
            if (!Matches(cobro, pago, evt))
                Evento("EVENTO_CONTRATO_INCONSISTENTE", pago.Id);
        }
        var calculado = cobro.ValorTotal - total;
        if (calculado != cobro.SaldoPendiente || saldo != cobro.SaldoPendiente)
            Libro("SALDO_NO_CONCILIADO");
        // Anulado no tiene semántica de reversión en este dominio: no se inventa una corrección.
        if (cobro.Estado == EstadoCobro.Anulado)
            findings.Add(new("COBRO_ANULADO_REVISION_MANUAL"));
        else
        {
            var esperado = calculado == 0 ? EstadoCobro.Pagado :
                pagos.Count == 0 ? EstadoCobro.Pendiente : EstadoCobro.Parcial;
            if (cobro.Estado != esperado)
                Libro("ESTADO_NO_CONCILIADO");
        }
        return new(cobro.Id, cobro.Moneda, cobro.ValorTotal, cobro.SaldoPendiente, total,
            calculado, pagos.Count, pendientes, publicados, sinRegistro, libroConsistente,
            eventosValidos && sinRegistro == 0, findings.Count != 0, findings.AsReadOnly());
    }

    private static bool Matches(Cobro cobro, Pago pago, OutboxEvent evt)
    {
        if (cobro.OrganizacionId is not Guid org || evt.Id != pago.Id ||
            evt.OrganizacionId != org || evt.OcurridoUtc != pago.FechaCreacionUtc ||
            evt.PayloadJson is null || evt.PayloadJson.Length > 4096)
            return false;
        try
        {
            // La fábrica es la fuente única del contrato de integración actual.
            var expected = OutboxEvent.FromPayment(pago, org, cobro.Moneda);
            if (evt.TipoEvento != expected.TipoEvento)
                return false;
            using var actualJson = JsonDocument.Parse(evt.PayloadJson);
            using var expectedJson = JsonDocument.Parse(expected.PayloadJson);
            return JsonElement.DeepEquals(actualJson.RootElement, expectedJson.RootElement);
        }
        catch (JsonException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
