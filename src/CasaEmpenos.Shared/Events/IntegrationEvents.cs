namespace CasaEmpenos.Shared.Events;

/// <summary>
/// Evento que cruza el límite de un módulo. Vive en el proyecto <c>*.Contracts</c> del módulo que lo publica,
/// así los demás módulos dependen solo del contrato y no de los internos.
/// </summary>
public interface IIntegrationEvent
{
    Guid Id { get; }
    DateTimeOffset OcurridoEn { get; }
}

public abstract record IntegrationEvent : IIntegrationEvent
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public DateTimeOffset OcurridoEn { get; init; } = DateTimeOffset.UtcNow;
}

public interface IIntegrationEventHandler<in TEvent>
    where TEvent : IIntegrationEvent
{
    Task Handle(TEvent evento, CancellationToken ct);
}

public interface IEventBus
{
    Task Publish(IIntegrationEvent evento, CancellationToken ct);
}
