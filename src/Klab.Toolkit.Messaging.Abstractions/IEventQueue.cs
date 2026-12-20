using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Klab.Toolkit.Messaging;

/// <summary>
/// Interface for a event queue
/// </summary>
public interface IEventQueue
{
    /// <summary>
    /// Enqueues an event
    /// </summary>
    /// <param name="event"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task EnqueueAsync(EventBase @event, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an event as successfully processed.
    /// </summary>
    /// <param name="event">The processed event.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    Task CompleteAsync(EventBase @event, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Marks an event as unsuccessfully processed.
    /// </summary>
    /// <param name="event">The event that failed processing.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    Task FailAsync(EventBase @event, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Dequeues events
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    IAsyncEnumerable<EventBase> DequeueAsync(CancellationToken cancellationToken = default);
}

