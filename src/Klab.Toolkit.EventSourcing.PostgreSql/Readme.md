# Klab.Toolkit.EventSourcing.PostgreSql

A PostgreSQL-backed append-only event store for event-sourced aggregates.

## Usage

```csharp
using Klab.Toolkit.EventSourcing;
using Klab.Toolkit.EventSourcing.PostgreSql;
using Npgsql;

NpgsqlDataSource dataSource = NpgsqlDataSource.Create(connectionString);
PostgreSqlEventStore eventStore = new(dataSource);
await eventStore.InitializeAsync();

Guid orderId = Guid.NewGuid();
EventData orderPlaced = EventData.Create(
    "OrderPlaced",
    new { OrderId = orderId, Amount = 25.50m },
    metadata: new { CorrelationId = Guid.NewGuid() });
EventData orderPlacedIntegrationEvent = EventData.Create(
    "OrderPlacedIntegrationEvent.v1",
    new { OrderId = orderId, Amount = 25.50m });

await eventStore.AppendAsync(orderId, expectedVersion: 0, [orderPlaced], outboxMessages: [orderPlacedIntegrationEvent]);
IReadOnlyList<StoredEvent> history = await eventStore.ReadAsync(orderId);
```

`expectedVersion` is the stream version observed when the aggregate was loaded. A mismatch throws `EventStreamConcurrencyException`. Event type names and event versions are persisted as supplied; keep event type names stable and version payloads deliberately when evolving the schema.

The store creates `klab_event_store_events` and `klab_event_store_outbox` when `InitializeAsync` is called. Stream events and outbox messages are committed atomically. The store does not manage aggregates or build projections. Keep the supplied `NpgsqlDataSource` alive for the lifetime of the store and dispose it with the application.
