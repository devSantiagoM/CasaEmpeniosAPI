using Microsoft.EntityFrameworkCore;

namespace CasaEmpenos.Shared.Outbox;

public static class OutboxModelBuilderExtensions
{
    /// <summary>Agrega las tablas <c>outbox_messages</c> y <c>processed_messages</c> al esquema del módulo.</summary>
    public static ModelBuilder AddOutboxAndInbox(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxMessage>(builder =>
        {
            builder.ToTable("outbox_messages");
            builder.HasKey(m => m.Id);
            builder.Property(m => m.Type).HasMaxLength(500);
            builder.Property(m => m.Content).HasColumnType("jsonb");
            builder.HasIndex(m => m.OccurredOnUtc).HasFilter("processed_on_utc IS NULL");
        });

        modelBuilder.Entity<ProcessedMessage>(builder =>
        {
            builder.ToTable("processed_messages");
            builder.HasKey(m => new { m.MessageId, m.Consumer });
            builder.Property(m => m.Consumer).HasMaxLength(300);
        });

        return modelBuilder;
    }
}

public static class InboxExtensions
{
    public static Task<bool> YaProcesadoAsync(this DbContext db, Guid messageId, string consumer, CancellationToken ct) =>
        db.Set<ProcessedMessage>().AnyAsync(m => m.MessageId == messageId && m.Consumer == consumer, ct);

    /// <summary>Se guarda en el mismo <c>SaveChanges</c> que el efecto del handler.</summary>
    public static void MarcarProcesado(this DbContext db, Guid messageId, string consumer, DateTimeOffset ahora) =>
        db.Set<ProcessedMessage>().Add(new ProcessedMessage
        {
            MessageId = messageId,
            Consumer = consumer,
            ProcessedOnUtc = ahora,
        });
}
