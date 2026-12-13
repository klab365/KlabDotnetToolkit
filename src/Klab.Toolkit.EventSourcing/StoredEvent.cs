using System;
using System.Text.Json;

namespace Klab.Toolkit.EventSourcing;

/// <summary>
/// Represents an event persisted in a stream.
/// </summary>
public sealed record StoredEvent(
    Guid EventId,
    Guid StreamId,
    long StreamVersion,
    string EventType,
    int EventVersion,
    JsonElement Data,
    JsonElement? Metadata,
    DateTimeOffset OccurredAt);
