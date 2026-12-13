using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Klab.Toolkit.EventSourcing.Messaging;

/// <summary>
/// Polls and delivers durable outbox messages in the background.
/// </summary>
public sealed class OutboxDispatcherHostedService : BackgroundService
{
    private readonly OutboxDispatcher _dispatcher;
    private readonly OutboxDispatcherOptions _options;
    private readonly ILogger<OutboxDispatcherHostedService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="OutboxDispatcherHostedService"/> class.
    /// </summary>
    public OutboxDispatcherHostedService(
        OutboxDispatcher dispatcher,
        OutboxDispatcherOptions options,
        ILogger<OutboxDispatcherHostedService> logger)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _dispatcher = dispatcher;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            int dispatchedCount;
            try
            {
                dispatchedCount = await _dispatcher.DispatchBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Outbox batch dispatch failed.");
                dispatchedCount = 0;
            }

            if (dispatchedCount < _options.BatchSize)
            {
                try
                {
                    await Task.Delay(_options.PollingInterval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
