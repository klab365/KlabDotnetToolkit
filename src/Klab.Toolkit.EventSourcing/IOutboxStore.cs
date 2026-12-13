using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Klab.Toolkit.EventSourcing;

/// <summary>
/// Provides leased outbox message storage.
/// </summary>
public interface IOutboxStore
{
    /// <summary>
    /// Claims a batch of messages that are ready to publish.
    /// </summary>
    Task<IReadOnlyList<OutboxMessage>> ClaimAsync(int batchSize, TimeSpan leaseDuration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a claimed message as published.
    /// </summary>
    Task MarkPublishedAsync(Guid messageId, Guid leaseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Schedules a claimed message for another attempt.
    /// </summary>
    Task ScheduleRetryAsync(Guid messageId, Guid leaseId, DateTimeOffset availableAt, string error, CancellationToken cancellationToken = default);
}
