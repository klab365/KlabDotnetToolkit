using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;

namespace Klab.Toolkit.EventSourcing.PostgreSql;

internal sealed class PostgreSqlEventStoreInitializer : IHostedService
{
    private readonly PostgreSqlEventStore _eventStore;

    public PostgreSqlEventStoreInitializer(PostgreSqlEventStore eventStore)
    {
        _eventStore = eventStore;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        return _eventStore.InitializeAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
