using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Klab.Toolkit.Messaging;

namespace Klab.Toolkit.EventSourcing.Messaging;

internal sealed class MediatorOutboxEventRegistration<TEvent> : IMediatorOutboxEventRegistration
    where TEvent : EventBase
{
    private readonly Func<JsonElement, TEvent> _deserialize;

    public MediatorOutboxEventRegistration(string eventType, Func<JsonElement, TEvent> deserialize)
    {
        EventType = eventType;
        _deserialize = deserialize;
    }

    public string EventType { get; }

    public async Task PublishAsync(IMediator mediator, JsonElement data, CancellationToken cancellationToken)
    {
        TEvent @event = _deserialize(data);
        Klab.Toolkit.Results.Result result = await mediator.PublishAndWaitAsync(@event, cancellationToken);
        if (result.IsFailure)
        {
            throw new InvalidOperationException($"Mediator publication failed for outbox event '{EventType}': {result.Error}");
        }
    }
}
