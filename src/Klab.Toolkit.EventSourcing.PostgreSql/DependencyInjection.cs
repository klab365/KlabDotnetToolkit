using System;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Klab.Toolkit.EventSourcing.PostgreSql;

/// <summary>
/// Registers PostgreSQL event-sourcing services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the PostgreSQL event store, outbox store, and schema initializer.
    /// </summary>
    public static IServiceCollection AddKlabToolkitEventSourcingPostgreSql(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        services.AddSingleton<NpgsqlDataSource>(_ => NpgsqlDataSource.Create(connectionString));
        services.AddSingleton<PostgreSqlEventStore>();
        services.AddSingleton<IEventStore>(serviceProvider => serviceProvider.GetRequiredService<PostgreSqlEventStore>());
        services.AddSingleton<IOutboxStore>(serviceProvider => serviceProvider.GetRequiredService<PostgreSqlEventStore>());
        services.AddSingleton<EventSourcedRepository>();
        services.AddHostedService<PostgreSqlEventStoreInitializer>();
        return services;
    }
}
