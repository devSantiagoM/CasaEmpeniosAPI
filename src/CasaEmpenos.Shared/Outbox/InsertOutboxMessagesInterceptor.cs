using CasaEmpenos.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CasaEmpenos.Shared.Outbox;

/// <summary>
/// Antes de guardar, toma los eventos que acumularon los agregados y los agrega como filas de
/// <c>outbox_messages</c> en el mismo <c>SaveChanges</c>: cambio y evento se confirman en un solo commit.
/// </summary>
public sealed class InsertOutboxMessagesInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is not null)
        {
            InsertarMensajes(eventData.Context);
        }

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            InsertarMensajes(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void InsertarMensajes(DbContext context)
    {
        var agregados = context.ChangeTracker
            .Entries<AggregateRoot>()
            .Select(entry => entry.Entity)
            .Where(agregado => agregado.Eventos.Count > 0)
            .ToList();

        if (agregados.Count == 0)
        {
            return;
        }

        var mensajes = agregados
            .SelectMany(agregado => agregado.Eventos)
            .Select(OutboxMessage.From)
            .ToList();

        foreach (var agregado in agregados)
        {
            agregado.LimpiarEventos();
        }

        context.Set<OutboxMessage>().AddRange(mensajes);
    }
}
