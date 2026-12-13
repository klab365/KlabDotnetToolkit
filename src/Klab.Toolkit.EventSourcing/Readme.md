# Klab.Toolkit.EventSourcing

Persistence-independent contracts and delivery primitives for event-sourced applications.

The package defines versioned event payloads, event streams, optimistic concurrency, and an outbox dispatcher contract. A persistence provider implements `IEventStore` and `IOutboxStore`; consumers implement `IOutboxMessagePublisher` to connect durable messages to their messaging system.

Outbox delivery is at-least-once. Publishers and handlers must be idempotent. Event type names should be stable application-defined identifiers, and event versions should be evolved deliberately.
