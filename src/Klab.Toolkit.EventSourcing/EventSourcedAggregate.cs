using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Klab.Toolkit.EventSourcing;

/// <summary>
/// Tracks an aggregate's version, pending events, and event replay.
/// </summary>
public abstract class EventSourcedAggregate
{
    private readonly List<EventData> _uncommittedEvents = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="EventSourcedAggregate"/> class.
    /// </summary>
    protected EventSourcedAggregate(Guid id)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        Id = id;
    }

    /// <summary>
    /// Gets the aggregate identifier.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Gets the last committed stream version.
    /// </summary>
    public long Version { get; private set; }

    /// <summary>
    /// Gets events raised since the aggregate was loaded or last saved.
    /// </summary>
    public IReadOnlyList<EventData> UncommittedEvents => _uncommittedEvents;

    /// <summary>
    /// Rehydrates the aggregate from its event stream. This can only be called on a new aggregate instance.
    /// </summary>
    public void LoadFromHistory(IReadOnlyList<StoredEvent> history)
    {
        ArgumentNullException.ThrowIfNull(history);
        if (Version != 0 || _uncommittedEvents.Count != 0)
        {
            throw new InvalidOperationException("History can only be loaded into a new aggregate instance.");
        }

        long expectedVersion = 1;
        foreach (StoredEvent @event in history)
        {
            if (@event.StreamId != Id || @event.StreamVersion != expectedVersion)
            {
                throw new InvalidOperationException("The event history does not belong to this aggregate or contains a version gap.");
            }

            ApplyEvent(@event.EventType, @event.EventVersion, @event.Data, @event.Metadata);
            Version = @event.StreamVersion;
            expectedVersion++;
        }
    }

    /// <summary>
    /// Applies an event to the aggregate and records it as uncommitted.
    /// </summary>
    protected void RaiseEvent(EventData eventData)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        ArgumentException.ThrowIfNullOrWhiteSpace(eventData.EventType);
        ArgumentOutOfRangeException.ThrowIfLessThan(eventData.EventVersion, 1);

        ApplyEvent(eventData.EventType, eventData.EventVersion, eventData.Data, eventData.Metadata);
        _uncommittedEvents.Add(eventData);
    }

    /// <summary>
    /// Applies the event payload to the aggregate's current state.
    /// </summary>
    protected abstract void ApplyEvent(string eventType, int eventVersion, JsonElement data, JsonElement? metadata);

    internal void MarkChangesAsCommitted()
    {
        Version += _uncommittedEvents.Count;
        _uncommittedEvents.Clear();
    }
}
