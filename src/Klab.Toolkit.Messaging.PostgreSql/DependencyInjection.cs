using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Klab.Toolkit.Messaging.PostgreSql;

/// <summary>
/// Registers PostgreSQL outbox services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers a PostgreSQL-backed outbox queue for the specified context type.
    /// </summary>
    /// <typeparam name="TContext">The application's Entity Framework context.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional outbox settings.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddKlabToolkitPostgresOutbox<TContext>(
        this IServiceCollection services,
        Action<PgOutboxOptions>? configure = null)
        where TContext : DbContext
    {
        PgOutboxOptions options = new()
        {
            ConsumerName = typeof(TContext).FullName ?? typeof(TContext).Name
        };
        configure?.Invoke(options);
        ValidateOptions(options);
        services.ConfigureDbContext<TContext>(builder => builder.ReplaceService<IModelCustomizer, PgOutboxModelCustomizer>());
        services.RemoveAll<IEventQueue>();
        services.AddSingleton(options);
        services.AddSingleton<IEventQueue, PgOutboxEventQueue<TContext>>();
        services.AddScoped<IEventHandlerInbox, PgEventHandlerInbox<TContext>>();
        return services;
    }

    /// <summary>
    /// Adds an event to the outbox in the current context transaction.
    /// </summary>
    /// <param name="context">The application's Entity Framework context.</param>
    /// <param name="event">The event to persist.</param>
    /// <returns>The context.</returns>
    public static DbContext AddOutboxEvent(this DbContext context, EventBase @event)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(@event);

        context.Set<OutboxMessage>().Add(new OutboxMessage
        {
            Id = @event.Id,
            EventType = @event.GetType().AssemblyQualifiedName
                ?? throw new InvalidOperationException("Event type must have an assembly-qualified name."),
            Payload = System.Text.Json.JsonSerializer.Serialize(@event, @event.GetType()),
            CreatedAt = @event.CreatedAt,
            Status = OutboxMessageStatus.Pending
        });
        return context;
    }

    private static void ValidateOptions(PgOutboxOptions options)
    {
        if (options.PollInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Poll interval must be greater than zero.");
        }

        if (options.LockDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Lock duration must be greater than zero.");
        }

        if (options.CleanupInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Cleanup interval must be greater than zero.");
        }

        if (options.ProcessedMessageRetention < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Processed message retention cannot be negative.");
        }

        if (options.FailedMessageRetention < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Failed message retention cannot be negative.");
        }

        if (options.InboxRetention < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Inbox retention cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(options.ConsumerName))
        {
            throw new ArgumentException("Consumer name must not be empty.", nameof(options));
        }
    }
}
