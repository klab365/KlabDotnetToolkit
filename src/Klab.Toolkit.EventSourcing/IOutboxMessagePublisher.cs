using System.Threading;
using System.Threading.Tasks;

namespace Klab.Toolkit.EventSourcing;

/// <summary>
/// Publishes a claimed outbox message to a messaging system.
/// </summary>
public interface IOutboxMessagePublisher
{
    /// <summary>
    /// Publishes an outbox message.
    /// </summary>
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}
