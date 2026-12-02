using CasaEmpenos.Shared.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CasaEmpenos.Shared.Outbox;

public sealed class OutboxOptions
{
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(2);
    public int BatchSize { get; set; } = 20;
    public int MaxAttempts { get; set; } = 5;
}

/// <summary>
/// Lee los mensajes pendientes del outbox de un módulo y los entrega a los handlers suscritos.
/// <list type="bullet">
/// <item><c>FOR UPDATE SKIP LOCKED</c> permite correr varias instancias de la API sin entregar dos veces el mismo lote.</item>
/// <item>Si un handler falla, el mensaje queda pendiente y se reintenta hasta <see cref="OutboxOptions.MaxAttempts"/>.
/// Después queda en la tabla con su error, para revisarlo a mano.</item>
/// <item>Cada mensaje se entrega en su propio scope de DI: un handler que falla no contamina al siguiente.</item>
/// </list>
/// </summary>
public sealed class OutboxProcessor<TContext>(
    IServiceScopeFactory scopeFactory,
    IOptions<OutboxOptions> options,
    TimeProvider timeProvider,
    ILogger<OutboxProcessor<TContext>> logger) : BackgroundService
    where TContext : DbContext
{
    private readonly OutboxOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_options.Interval, timeProvider);

        do
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Error procesando el outbox de {Context}", typeof(TContext).Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task<int> ProcessBatchAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        var schema = db.Model.GetDefaultSchema() ?? "public";

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // El esquema sale del modelo de EF (no de una entrada del usuario), por eso se concatena.
        var sql =
            $"SELECT * FROM \"{schema}\".outbox_messages " +
            "WHERE processed_on_utc IS NULL AND attempts < {0} " +
            "ORDER BY occurred_on_utc " +
            "LIMIT {1} " +
            "FOR UPDATE SKIP LOCKED";

        var mensajes = await db.Set<OutboxMessage>()
            .FromSqlRaw(sql, _options.MaxAttempts, _options.BatchSize)
            .ToListAsync(ct);

        foreach (var mensaje in mensajes)
        {
            try
            {
                var evento = OutboxSerializer.Deserialize(mensaje.Type, mensaje.Content);

                await using var handlerScope = scopeFactory.CreateAsyncScope();
                var bus = handlerScope.ServiceProvider.GetRequiredService<IEventBus>();
                await bus.Publish(evento, ct);

                mensaje.ProcessedOnUtc = timeProvider.GetUtcNow();
                mensaje.Error = null;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                mensaje.Attempts++;
                mensaje.Error = ex.ToString() is { Length: > 4000 } texto ? texto[..4000] : ex.ToString();
                logger.LogWarning(ex, "Falló el mensaje {MessageId} ({Type}), intento {Attempt}",
                    mensaje.Id, mensaje.Type, mensaje.Attempts);
            }
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return mensajes.Count;
    }
}
