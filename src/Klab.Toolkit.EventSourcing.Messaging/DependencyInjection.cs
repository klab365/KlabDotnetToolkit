using System;
using System.Text.Json;
using Klab.Toolkit.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace Klab.Toolkit.EventSourcing.Messaging;

/// <summary>
/// Registers event-sourcing integrations with the Klab messaging mediator.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the outbox publisher that dispatches messages through the mediator.
    /// </summary>
    public static IServiceCollection AddKlabToolkitEventSourcingMediator(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IOutboxMessagePublisher>(serviceProvider => new MediatorOutboxMessagePublisher(
            serviceProvider.GetRequiredService<IMediator>(),
            serviceProvider.GetServices<IMediatorOutboxEventRegistration>()));
        return services;
    }

    /// <summary>
    /// Registers a serialized outbox event type for mediator publication.
    /// </summary>
    public static IServiceCollection AddMediatorOutboxEvent<TEvent>(
        this IServiceCollection services,
        string eventType,
        Func<JsonElement, TEvent> deserialize)
        where TEvent : EventBase
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        ArgumentNullException.ThrowIfNull(deserialize);
        services.AddSingleton<IMediatorOutboxEventRegistration>(new MediatorOutboxEventRegistration<TEvent>(eventType, deserialize));
        return services;
    }

    /// <summary>
    /// Registers the outbox dispatcher as a background service.
    /// </summary>
    public static IServiceCollection AddKlabToolkitEventSourcingOutbox(this IServiceCollection services, OutboxDispatcherOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        OutboxDispatcherOptions dispatcherOptions = options ?? new OutboxDispatcherOptions();
        dispatcherOptions.Validate();
        services.AddSingleton(dispatcherOptions);
        services.AddSingleton<OutboxDispatcher>();
        services.AddHostedService<OutboxDispatcherHostedService>();
        return services;
    }
}
