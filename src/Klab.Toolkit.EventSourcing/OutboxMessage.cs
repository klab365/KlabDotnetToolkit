using System;
using System.Text.Json;

namespace Klab.Toolkit.EventSourcing;

/// <summary>
/// Represents a durable message ready for publication.
/// </summary>
public sealed record OutboxMessage(
    Guid MessageId,
    string EventType,
    int EventVersion,
    JsonElement Data,
    JsonElement? Metadata,
    DateTimeOffset OccurredAt,
    int AttemptCount,
    Guid LeaseId);
