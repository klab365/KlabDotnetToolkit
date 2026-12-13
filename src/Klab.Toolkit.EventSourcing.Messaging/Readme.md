# Klab.Toolkit.EventSourcing.Messaging

Connects the event-sourcing outbox publisher abstraction to `Klab.Toolkit.Messaging`.

Register each durable integration-event name with a deserializer, then register the publisher:

```csharp
services.AddKlabToolkitEventSourcingPostgreSql(connectionString);
services.AddMediatorOutboxEvent<OrderPlacedIntegrationEvent>(
    "OrderPlaced.v1",
    json => JsonSerializer.Deserialize<OrderPlacedIntegrationEvent>(json.GetRawText())!);
services.AddKlabToolkitEventSourcingMediator();
services.AddKlabToolkitEventSourcingOutbox();
```

Register `AddKlabToolkitEventSourcingPostgreSql(connectionString)` as well to provide the PostgreSQL event/outbox stores. The publisher routes only registered event names. The deserializer is supplied by the application so it can use source-generated JSON metadata where required. Delivery is at-least-once; event handlers must be idempotent.
