using System;
using System.Threading;
using System.Threading.Tasks;
using Klab.Toolkit.Results;

namespace Klab.Toolkit.Messaging;

/// <summary>
/// Executes event handlers with durable duplicate detection.
/// </summary>
public interface IEventHandlerInbox
{
    /// <summary>
    /// Processes an event once for the configured consumer.
    /// </summary>
    /// <param name="event">The event being processed.</param>
    /// <param name="processHandlers">The handler execution callback.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The handler results.</returns>
    Task<Result[]> ProcessAsync(
        EventBase @event,
        Func<CancellationToken, Task<Result[]>> processHandlers,
        CancellationToken cancellationToken = default);
}
