using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Klab.Toolkit.EventSourcing;

/// <summary>
/// Loads and saves event-sourced aggregates using an event store.
/// </summary>
public sealed class EventSourcedRepository
{
    private readonly IEventStore _eventStore;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventSourcedRepository"/> class.
    /// </summary>
    public EventSourcedRepository(IEventStore eventStore)
    {
        ArgumentNullException.ThrowIfNull(eventStore);
        _eventStore = eventStore;
    }

    /// <summary>
    /// Loads and rehydrates an aggregate from its stream.
    /// </summary>
    public async Task<TAggregate> LoadAsync<TAggregate>(Guid aggregateId, Func<Guid, TAggregate> aggregateFactory, CancellationToken cancellationToken = default)
        where TAggregate : EventSourcedAggregate
    {
        ArgumentNullException.ThrowIfNull(aggregateFactory);
        TAggregate aggregate = aggregateFactory(aggregateId);
        if (aggregate.Id != aggregateId)
        {
            throw new InvalidOperationException("The aggregate factory returned an aggregate with a different identifier.");
        }

        IReadOnlyList<StoredEvent> history = await _eventStore.ReadAsync(aggregateId, cancellationToken: cancellationToken);
        aggregate.LoadFromHistory(history);
        return aggregate;
    }

    /// <summary>
    /// Appends the aggregate's pending events and associated outbox messages atomically.
    /// </summary>
    public async Task SaveAsync(EventSourcedAggregate aggregate, IReadOnlyCollection<EventData>? outboxMessages = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(aggregate);
        if (aggregate.UncommittedEvents.Count == 0)
        {
            if (outboxMessages is { Count: > 0 })
            {
                throw new InvalidOperationException("Outbox messages must be committed together with aggregate events.");
            }

            return;
        }

        await _eventStore.AppendAsync(aggregate.Id, aggregate.Version, aggregate.UncommittedEvents, outboxMessages, cancellationToken);
        aggregate.MarkChangesAsCommitted();
    }
}
