using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Klab.Toolkit.Messaging;

namespace Klab.Toolkit.EventSourcing.Messaging;

internal interface IMediatorOutboxEventRegistration
{
    string EventType { get; }

    Task PublishAsync(IMediator mediator, JsonElement data, CancellationToken cancellationToken);
}
