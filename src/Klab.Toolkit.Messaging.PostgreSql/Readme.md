# Klab.Toolkit.Messaging.PostgreSql

PostgreSQL transactional outbox integration for `Klab.Toolkit.Messaging` and Entity Framework Core.

Register messaging and the outbox after registering the application context:

```csharp
services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
services.AddKlabToolkitMessaging();
services.AddKlabToolkitPostgresOutbox<AppDbContext>(options =>
{
    options.ProcessedMessageRetention = TimeSpan.FromDays(7);
    options.FailedMessageRetention = TimeSpan.FromDays(30);
    options.ConsumerName = "orders-api";
    options.InboxRetention = TimeSpan.FromDays(90);
});
```

Add an event to the current context before saving application changes:

```csharp
dbContext.AddOutboxEvent(new OrderConfirmed(orderId));
await dbContext.SaveChangesAsync(cancellationToken);
```

The application must create and migrate the `klab_outbox_messages` table through its normal EF Core migration workflow. The outbox event and tracked application changes are committed in the same `SaveChangesAsync` transaction. Use `AddOutboxEvent` for this guarantee; calling `IMediator.PublishAsync` writes through the queue separately and is not atomic with other context changes.

Delivery is at least once. The PostgreSQL integration adds an inbox for registered `IEventHandler<T>` handlers: handler database changes and the inbox receipt share one transaction, and duplicate event idempotency keys are skipped. Handler classes run sequentially within that transaction. Set a stable, distinct `ConsumerName` when multiple consumers share the same database. Local function subscriptions and external side effects are not covered by the inbox.

For external APIs that accept idempotency keys, pass `@event.IdempotencyKey`; it remains stable across outbox retries. If one event causes multiple different operations, derive a stable operation-specific key from it, such as `$"{@event.IdempotencyKey}:charge"`. The external system must honor the key.

Processed outbox entries are removed after seven days by default, failed entries after 30 days, and inbox receipts after 90 days. Retention and polling/lease settings are configurable with `PgOutboxOptions`.
