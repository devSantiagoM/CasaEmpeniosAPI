using CasaEmpenos.Modules.Caja.Domain;
using CasaEmpenos.Modules.Caja.Infrastructure;
using CasaEmpenos.Modules.Contratos.Contracts;
using CasaEmpenos.Shared.Domain;
using CasaEmpenos.Shared.Events;
using CasaEmpenos.Shared.Outbox;
using CasaEmpenos.Shared.Time;
using Microsoft.Extensions.Logging;

namespace CasaEmpenos.Modules.Caja.EventHandlers;

/// <summary>
/// Traduce los eventos de Contratos en movimientos de caja.
/// Es idempotente: si el mismo evento llega dos veces (el outbox entrega "al menos una vez"),
/// el segundo intento se descarta gracias a <c>processed_messages</c>.
/// </summary>
internal sealed class MovimientosPorContratos(
    CajaDbContext db,
    ICalendario calendario,
    ILogger<MovimientosPorContratos> logger) :
    IIntegrationEventHandler<ContratoCreado>,
    IIntegrationEventHandler<ContratoRenovado>,
    IIntegrationEventHandler<ContratoRescatado>
{
    public Task Handle(ContratoCreado evento, CancellationToken ct) => RegistrarAsync(
        evento,
        TipoMovimiento.Egreso,
        $"Desembolso del contrato N° {evento.NumeroComprobante}",
        evento.Moneda,
        evento.Capital,
        evento.ContratoId,
        evento.Usuario,
        ct);

    public Task Handle(ContratoRenovado evento, CancellationToken ct) => RegistrarAsync(
        evento,
        TipoMovimiento.Ingreso,
        $"Renovación del contrato N° {evento.NumeroComprobante} (intereses y cargos)",
        evento.Moneda,
        evento.MontoCobrado,
        evento.ContratoId,
        evento.Usuario,
        ct);

    public Task Handle(ContratoRescatado evento, CancellationToken ct) => RegistrarAsync(
        evento,
        TipoMovimiento.Ingreso,
        $"Rescate del contrato N° {evento.NumeroComprobante} (capital, intereses y cargos)",
        evento.Moneda,
        evento.Total,
        evento.ContratoId,
        evento.Usuario,
        ct);

    private async Task RegistrarAsync(
        IIntegrationEvent evento,
        TipoMovimiento tipo,
        string concepto,
        Moneda moneda,
        decimal monto,
        Guid contratoId,
        string usuario,
        CancellationToken ct)
    {
        var consumidor = $"Caja.{evento.GetType().Name}";

        if (await db.YaProcesadoAsync(evento.Id, consumidor, ct))
        {
            logger.LogInformation("Evento {EventoId} ya procesado por {Consumidor}; se descarta", evento.Id, consumidor);
            return;
        }

        if (monto > 0)
        {
            db.Movimientos.Add(MovimientoCaja.Registrar(
                tipo, concepto, moneda, monto, contratoId, evento.Id, usuario, calendario.Ahora()));
        }

        // Movimiento y marca de "procesado" se guardan en el mismo commit.
        db.MarcarProcesado(evento.Id, consumidor, calendario.Ahora());
        await db.SaveChangesAsync(ct);
    }
}
