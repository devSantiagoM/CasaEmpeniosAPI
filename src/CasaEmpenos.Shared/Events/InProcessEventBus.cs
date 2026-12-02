using Microsoft.Extensions.DependencyInjection;

namespace CasaEmpenos.Shared.Events;

/// <summary>
/// Bus en memoria: entrega el evento a todos los handlers registrados para su tipo.
/// Solo lo usa el <c>OutboxProcessor</c>; los módulos nunca publican directamente.
/// </summary>
internal sealed class InProcessEventBus(IServiceProvider services) : IEventBus
{
    public async Task Publish(IIntegrationEvent evento, CancellationToken ct)
    {
        var handlerType = typeof(IIntegrationEventHandler<>).MakeGenericType(evento.GetType());
        var handle = handlerType.GetMethod("Handle")!;

        foreach (var handler in services.GetServices(handlerType))
        {
            await (Task)handle.Invoke(handler, [evento, ct])!;
        }
    }
}
