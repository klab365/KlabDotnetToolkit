using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Klab.Toolkit.Messaging.PostgreSql;

internal sealed class PgOutboxModelCustomizer : ModelCustomizer
{
    public PgOutboxModelCustomizer(ModelCustomizerDependencies dependencies)
        : base(dependencies)
    {
    }

    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);

        modelBuilder.Entity<InboxMessage>(entity =>
        {
            entity.ToTable("klab_inbox_messages");
            entity.HasKey(message => new { message.ConsumerName, message.IdempotencyKey });
            entity.Property(message => message.ConsumerName).HasColumnName("consumer_name");
            entity.Property(message => message.IdempotencyKey).HasColumnName("idempotency_key");
            entity.Property(message => message.ProcessedAt).HasColumnName("processed_at").IsRequired();
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("klab_outbox_messages");
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Id).HasColumnName("id");
            entity.Property(message => message.EventType).HasColumnName("event_type").IsRequired();
            entity.Property(message => message.Payload).HasColumnName("payload").IsRequired();
            entity.Property(message => message.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(message => message.Status).HasColumnName("status").IsRequired();
            entity.Property(message => message.LockedUntil).HasColumnName("locked_until");
            entity.Property(message => message.LeaseId).HasColumnName("lease_id");
            entity.HasIndex(message => new { message.Status, message.CreatedAt });
        });
    }
}
