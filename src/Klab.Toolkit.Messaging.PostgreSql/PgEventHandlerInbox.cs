using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Klab.Toolkit.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Klab.Toolkit.Messaging.PostgreSql;

internal sealed class PgEventHandlerInbox<TContext> : IEventHandlerInbox where TContext : DbContext
{
    private readonly TContext _context;
    private readonly PgOutboxOptions _options;
    private readonly ILogger<PgEventHandlerInbox<TContext>> _logger;

    public PgEventHandlerInbox(
        TContext context,
        PgOutboxOptions options,
        ILogger<PgEventHandlerInbox<TContext>> logger)
    {
        _context = context;
        _options = options;
        _logger = logger;
    }

    public async Task<Result[]> ProcessAsync(
        EventBase @event,
        Func<CancellationToken, Task<Result[]>> processHandlers,
        CancellationToken cancellationToken = default)
    {
        await using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        InboxMessage receipt = new()
        {
            ConsumerName = _options.ConsumerName,
            IdempotencyKey = @event.IdempotencyKey,
            ProcessedAt = DateTime.UtcNow
        };
        _context.Set<InboxMessage>().Add(receipt);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await transaction.RollbackAsync(cancellationToken);
            _context.Entry(receipt).State = EntityState.Detached;
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Skipped duplicate event {IdempotencyKey} for consumer {ConsumerName}", @event.IdempotencyKey, _options.ConsumerName);
            }
            return [];
        }

        try
        {
            Result[] results = await processHandlers(cancellationToken);
            if (results.Any(result => result.IsFailure))
            {
                await transaction.RollbackAsync(cancellationToken);
                return results;
            }

            await transaction.CommitAsync(cancellationToken);
            return results;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
