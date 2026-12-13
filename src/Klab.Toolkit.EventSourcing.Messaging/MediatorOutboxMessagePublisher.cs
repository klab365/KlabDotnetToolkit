using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Klab.Toolkit.Messaging;

namespace Klab.Toolkit.EventSourcing.Messaging;

/// <summary>
/// Publishes outbox messages to registered mediator event types.
/// </summary>
public sealed class MediatorOutboxMessagePublisher : IOutboxMessagePublisher
{
    private readonly IMediator _mediator;
    private readonly Dictionary<string, IMediatorOutboxEventRegistration> _registrations;

    /// <summary>
    /// Initializes a new instance of the <see cref="MediatorOutboxMessagePublisher"/> class.
    /// </summary>
    internal MediatorOutboxMessagePublisher(IMediator mediator, IEnumerable<IMediatorOutboxEventRegistration> registrations)
    {
        ArgumentNullException.ThrowIfNull(mediator);
        ArgumentNullException.ThrowIfNull(registrations);
        _mediator = mediator;
        _registrations = registrations.ToDictionary(registration => registration.EventType, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!_registrations.TryGetValue(message.EventType, out IMediatorOutboxEventRegistration? registration))
        {
            throw new InvalidOperationException($"No mediator event is registered for outbox event type '{message.EventType}'.");
        }

        return registration.PublishAsync(_mediator, message.Data, cancellationToken);
    }
}
