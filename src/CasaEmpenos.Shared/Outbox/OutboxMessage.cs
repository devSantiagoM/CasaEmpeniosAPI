using CasaEmpenos.Shared.Events;

namespace CasaEmpenos.Shared.Outbox;

/// <summary>
/// Fila de la tabla <c>outbox_messages</c> de cada módulo. Se inserta en la misma transacción
/// que el cambio de negocio y la procesa después el <see cref="OutboxProcessor{TContext}"/>.
/// </summary>
public sealed class OutboxMessage
{
    public Guid Id { get; init; }
    public string Type { get; init; } = default!;
    public string Content { get; init; } = default!;
    public DateTimeOffset OccurredOnUtc { get; init; }
    public DateTimeOffset? ProcessedOnUtc { get; set; }
    public int Attempts { get; set; }
    public string? Error { get; set; }

    public static OutboxMessage From(IIntegrationEvent evento) => new()
    {
        Id = evento.Id,
        Type = OutboxSerializer.TypeName(evento.GetType()),
        Content = OutboxSerializer.Serialize(evento),
        OccurredOnUtc = evento.OcurridoEn,
    };
}

/// <summary>
/// Fila de la tabla <c>processed_messages</c> (patrón inbox) del módulo que consume.
/// Permite descartar entregas repetidas: el outbox garantiza "al menos una vez", no "exactamente una vez".
/// </summary>
public sealed class ProcessedMessage
{
    public Guid MessageId { get; init; }
    public string Consumer { get; init; } = default!;
    public DateTimeOffset ProcessedOnUtc { get; init; }
}
