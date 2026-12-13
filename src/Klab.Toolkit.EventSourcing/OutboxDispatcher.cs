using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Klab.Toolkit.EventSourcing;

/// <summary>
/// Delivers durable outbox messages with at-least-once semantics.
/// </summary>
public sealed class OutboxDispatcher
{
    private readonly IOutboxStore _outboxStore;
    private readonly IOutboxMessagePublisher _publisher;
    private readonly OutboxDispatcherOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="OutboxDispatcher"/> class.
    /// </summary>
    public OutboxDispatcher(IOutboxStore outboxStore, IOutboxMessagePublisher publisher, OutboxDispatcherOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(outboxStore);
        ArgumentNullException.ThrowIfNull(publisher);
        _options = options ?? new OutboxDispatcherOptions();
        _options.Validate();
        _outboxStore = outboxStore;
        _publisher = publisher;
    }

    /// <summary>
    /// Publishes one claimed batch and returns the number of successfully delivered messages.
    /// </summary>
    public async Task<int> DispatchBatchAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<OutboxMessage> messages = await _outboxStore.ClaimAsync(_options.BatchSize, _options.LeaseDuration, cancellationToken);
        int deliveredCount = 0;

        foreach (OutboxMessage message in messages)
        {
            try
            {
                await _publisher.PublishAsync(message, cancellationToken);
                await _outboxStore.MarkPublishedAsync(message.MessageId, message.LeaseId, cancellationToken);
                deliveredCount++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                TimeSpan retryDelay = GetRetryDelay(message.AttemptCount);
                DateTimeOffset availableAt = DateTimeOffset.UtcNow.Add(retryDelay);
                string error = exception.ToString();
                if (error.Length > 4000)
                {
                    error = error[..4000];
                }

                await _outboxStore.ScheduleRetryAsync(message.MessageId, message.LeaseId, availableAt, error, cancellationToken);
            }
        }

        return deliveredCount;
    }

    private TimeSpan GetRetryDelay(int attemptCount)
    {
        double multiplier = Math.Pow(2, Math.Min(attemptCount - 1, 20));
        double delayTicks = Math.Min(_options.InitialRetryDelay.Ticks * multiplier, _options.MaximumRetryDelay.Ticks);
        return TimeSpan.FromTicks((long)delayTicks);
    }
}
