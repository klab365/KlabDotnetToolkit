using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Klab.Toolkit.EventSourcing;

/// <summary>
/// Provides append-only event stream persistence.
/// </summary>
public interface IEventStore
{
    /// <summary>
    /// Appends events and outbox messages atomically if the stream version matches.
    /// </summary>
    Task AppendAsync(Guid streamId, long expectedVersion, IReadOnlyCollection<EventData> events, IReadOnlyCollection<EventData>? outboxMessages = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads events from a stream after the specified version.
    /// </summary>
    Task<IReadOnlyList<StoredEvent>> ReadAsync(Guid streamId, long afterVersion = 0, CancellationToken cancellationToken = default);
}
