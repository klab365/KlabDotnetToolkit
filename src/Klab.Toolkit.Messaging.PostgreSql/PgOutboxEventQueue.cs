using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Klab.Toolkit.Messaging.PostgreSql;

internal sealed class PgOutboxEventQueue<TContext> : IEventQueue, IDisposable where TContext : DbContext
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PgOutboxEventQueue<TContext>> _logger;
    private readonly PgOutboxOptions _options;
    private readonly ConditionalWeakTable<EventBase, ClaimLease> _claims = new();
    private readonly SemaphoreSlim _cleanupLock = new(1, 1);
    private DateTime _lastCleanupAt = DateTime.MinValue;

    public PgOutboxEventQueue(
        IServiceScopeFactory scopeFactory,
        ILogger<PgOutboxEventQueue<TContext>> logger,
        PgOutboxOptions options)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options;
    }

    public async Task EnqueueAsync(EventBase @event, CancellationToken cancellationToken = default)
    {
        await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
        TContext context = scope.ServiceProvider.GetRequiredService<TContext>();
        context.AddOutboxEvent(@event);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async IAsyncEnumerable<EventBase> DequeueAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await CleanupIfDueAsync(cancellationToken);
            OutboxMessage? message = await ClaimNextAsync(cancellationToken);
            if (message is null)
            {
                await Task.Delay(_options.PollInterval, cancellationToken);
                continue;
            }

            EventBase @event;
            try
            {
                Type eventType = Type.GetType(message.EventType, throwOnError: true)!;
                @event = (EventBase)(JsonSerializer.Deserialize(message.Payload, eventType)
                    ?? throw new InvalidOperationException($"Could not deserialize outbox event '{message.EventType}'."));
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Could not deserialize outbox event {EventId} of type {EventType}", message.Id, message.EventType);
                await UpdateStatusAsync(message.Id, message.LeaseId!.Value, OutboxMessageStatus.Failed, cancellationToken);
                continue;
            }

            Guid leaseId = message.LeaseId!.Value;
            _claims.Add(@event, new ClaimLease(message.Id, leaseId));
            using CancellationTokenSource leaseCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            Task leaseRenewal = RenewLeaseAsync(message.Id, leaseId, leaseCancellation.Token);
            try
            {
                yield return @event;
            }
            finally
            {
                await leaseCancellation.CancelAsync();
                await leaseRenewal;
                _claims.Remove(@event);
            }
        }
    }

    public Task CompleteAsync(EventBase @event, CancellationToken cancellationToken = default)
    {
        return CompleteClaimAsync(@event, OutboxMessageStatus.Processed, cancellationToken);
    }

    public Task FailAsync(EventBase @event, CancellationToken cancellationToken = default)
    {
        return CompleteClaimAsync(@event, OutboxMessageStatus.Failed, cancellationToken);
    }

    private async Task CompleteClaimAsync(EventBase @event, string status, CancellationToken cancellationToken)
    {
        if (_claims.TryGetValue(@event, out ClaimLease? claim))
        {
            await UpdateStatusAsync(claim.MessageId, claim.LeaseId, status, cancellationToken);
        }
    }

    private async Task RenewLeaseAsync(Guid id, Guid leaseId, CancellationToken cancellationToken)
    {
        TimeSpan renewalInterval = TimeSpan.FromTicks(Math.Max(1, _options.LockDuration.Ticks / 2));
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(renewalInterval, cancellationToken);
                await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
                TContext context = scope.ServiceProvider.GetRequiredService<TContext>();
                DateTime lockedUntil = DateTime.UtcNow.Add(_options.LockDuration);
                int updated = await context.Set<OutboxMessage>()
                    .Where(message => message.Id == id
                        && message.Status == OutboxMessageStatus.Processing
                        && message.LeaseId == leaseId)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(message => message.LockedUntil, lockedUntil),
                        cancellationToken);
                if (updated == 0)
                {
                    return;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Could not renew the lease for outbox event {EventId}", id);
        }
    }

    private async Task<OutboxMessage?> ClaimNextAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
        TContext context = scope.ServiceProvider.GetRequiredService<TContext>();
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        List<OutboxMessage> messages = await context.Set<OutboxMessage>()
            .FromSqlRaw("SELECT * FROM klab_outbox_messages WHERE status = 'Pending' OR (status = 'Processing' AND locked_until < now()) ORDER BY created_at LIMIT 1 FOR UPDATE SKIP LOCKED")
            .ToListAsync(cancellationToken);
        OutboxMessage? message = messages.FirstOrDefault();
        if (message is null)
        {
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        message.Status = OutboxMessageStatus.Processing;
        message.LeaseId = Guid.NewGuid();
        message.LockedUntil = DateTime.UtcNow.Add(_options.LockDuration);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return message;
    }

    private async Task UpdateStatusAsync(Guid id, Guid leaseId, string status, CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
        TContext context = scope.ServiceProvider.GetRequiredService<TContext>();
        await context.Set<OutboxMessage>()
            .Where(message => message.Id == id
                && message.Status == OutboxMessageStatus.Processing
                && message.LeaseId == leaseId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(message => message.Status, status)
                    .SetProperty(message => message.LockedUntil, (DateTime?)null)
                    .SetProperty(message => message.LeaseId, (Guid?)null),
                cancellationToken);
    }

    private async Task CleanupIfDueAsync(CancellationToken cancellationToken)
    {
        await _cleanupLock.WaitAsync(cancellationToken);
        try
        {
            DateTime now = DateTime.UtcNow;
            if (now - _lastCleanupAt < _options.CleanupInterval)
            {
                return;
            }

            await using AsyncServiceScope scope = _scopeFactory.CreateAsyncScope();
            TContext context = scope.ServiceProvider.GetRequiredService<TContext>();
            DateTime processedBefore = now.Subtract(_options.ProcessedMessageRetention);
            DateTime failedBefore = now.Subtract(_options.FailedMessageRetention);
            DateTime inboxBefore = now.Subtract(_options.InboxRetention);
            await context.Set<InboxMessage>()
                .Where(message => message.ProcessedAt < inboxBefore)
                .ExecuteDeleteAsync(cancellationToken);
            await context.Set<OutboxMessage>()
                .Where(message =>
                    (message.Status == OutboxMessageStatus.Processed && message.CreatedAt < processedBefore)
                    || (message.Status == OutboxMessageStatus.Failed && message.CreatedAt < failedBefore))
                .ExecuteDeleteAsync(cancellationToken);
            _lastCleanupAt = now;
        }
        finally
        {
            _cleanupLock.Release();
        }
    }

    public void Dispose()
    {
        _cleanupLock.Dispose();
    }

    private sealed record ClaimLease(Guid MessageId, Guid LeaseId);
}
