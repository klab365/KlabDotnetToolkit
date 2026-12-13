using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Klab.Toolkit.EventSourcing.PostgreSql.Tests;

[Collection(PostgreSqlEventStoreCollection.Name)]
public sealed class PostgreSqlEventStoreTests : IClassFixture<PostgreSqlEventStoreFixture>, IAsyncLifetime
{
    private readonly PostgreSqlEventStoreFixture _fixture;
    private readonly PostgreSqlEventStore _eventStore;

    public PostgreSqlEventStoreTests(PostgreSqlEventStoreFixture fixture)
    {
        _fixture = fixture;
        _eventStore = fixture.EventStore;
    }

    public Task InitializeAsync()
    {
        return _fixture.ResetAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    [Fact]
    public async Task AppendAsync_ThenReadAsync_ReturnsEventsInStreamOrder()
    {
        Guid streamId = Guid.NewGuid();
        EventData firstEvent = EventData.Create("OrderPlaced", new { OrderId = streamId, Amount = 25.5m });
        EventData secondEvent = EventData.Create("OrderConfirmed", new { OrderId = streamId });

        await _eventStore.AppendAsync(streamId, 0, [firstEvent, secondEvent]);

        IReadOnlyList<StoredEvent> events = await _eventStore.ReadAsync(streamId);

        events.Should().HaveCount(2);
        events[0].StreamVersion.Should().Be(1);
        events[0].EventType.Should().Be("OrderPlaced");
        events[0].Data.GetProperty("Amount").GetDecimal().Should().Be(25.5m);
        events[1].StreamVersion.Should().Be(2);
        events[1].EventType.Should().Be("OrderConfirmed");
    }

    [Fact]
    public async Task AppendAsync_WithStaleExpectedVersion_ThrowsAndDoesNotAppend()
    {
        Guid streamId = Guid.NewGuid();
        await _eventStore.AppendAsync(
            streamId,
            0,
            [EventData.Create("OrderPlaced", new { })],
            [EventData.Create("OrderPlacedIntegrationEvent", new { })]);

        Func<Task> act = async () => await _eventStore.AppendAsync(
            streamId,
            0,
            [EventData.Create("OrderConfirmed", new { })],
            [EventData.Create("OrderConfirmedIntegrationEvent", new { })]);

        await act.Should().ThrowAsync<EventStreamConcurrencyException>()
            .Where(exception => exception.ExpectedVersion == 0 && exception.ActualVersion == 1);

        IReadOnlyList<StoredEvent> events = await _eventStore.ReadAsync(streamId);
        events.Should().ContainSingle();

        IReadOnlyList<OutboxMessage> messages = await ((IOutboxStore)_eventStore).ClaimAsync(10, TimeSpan.FromMinutes(1));
        messages.Should().ContainSingle();
        messages[0].EventType.Should().Be("OrderPlacedIntegrationEvent");
    }

    [Fact]
    public async Task EventSourcedRepository_SavesEventsAndRehydratesAggregate()
    {
        Guid orderId = Guid.NewGuid();
        EventSourcedRepository repository = new(_eventStore);
        OrderAggregate order = await repository.LoadAsync(orderId, id => new OrderAggregate(id));

        order.Place();
        await repository.SaveAsync(order, [EventData.Create("OrderPlacedIntegrationEvent", new { OrderId = orderId })]);

        OrderAggregate rehydratedOrder = await repository.LoadAsync(orderId, id => new OrderAggregate(id));

        rehydratedOrder.IsPlaced.Should().BeTrue();
        rehydratedOrder.Version.Should().Be(1);
        rehydratedOrder.UncommittedEvents.Should().BeEmpty();
        order.Version.Should().Be(1);
    }

    [Fact]
    public async Task OutboxDispatcher_WhenPublicationFails_RetriesAndThenMarksMessagePublished()
    {
        Guid streamId = Guid.NewGuid();
        await _eventStore.AppendAsync(
            streamId,
            0,
            [EventData.Create("OrderPlaced", new { })],
            [EventData.Create("OrderPlacedIntegrationEvent", new { })]);
        FlakyOutboxPublisher publisher = new();
        OutboxDispatcher dispatcher = new(
            (IOutboxStore)_eventStore,
            publisher,
            new OutboxDispatcherOptions
            {
                InitialRetryDelay = TimeSpan.Zero,
                MaximumRetryDelay = TimeSpan.Zero
            });

        int firstAttempt = await dispatcher.DispatchBatchAsync();
        int secondAttempt = await dispatcher.DispatchBatchAsync();
        int thirdAttempt = await dispatcher.DispatchBatchAsync();

        firstAttempt.Should().Be(0);
        secondAttempt.Should().Be(1);
        thirdAttempt.Should().Be(0);
        publisher.CallCount.Should().Be(2);
    }

    [Fact]
    public async Task ReadAsync_WithAfterVersion_ReturnsOnlyNewerEvents()
    {
        Guid streamId = Guid.NewGuid();
        await _eventStore.AppendAsync(streamId, 0,
        [
            EventData.Create("OrderPlaced", new { }),
            EventData.Create("OrderConfirmed", new { }),
            EventData.Create("OrderShipped", new { })
        ]);

        IReadOnlyList<StoredEvent> events = await _eventStore.ReadAsync(streamId, 2);

        events.Should().ContainSingle();
        events[0].EventType.Should().Be("OrderShipped");
    }
}

[CollectionDefinition(Name)]
public sealed class PostgreSqlEventStoreCollection : ICollectionFixture<PostgreSqlEventStoreFixture>
{
    public const string Name = "PostgreSQL event store";
}

internal sealed record OrderPlaced(Guid OrderId);

internal sealed class OrderAggregate : EventSourcedAggregate
{
    public OrderAggregate(Guid id) : base(id)
    {
    }

    public bool IsPlaced { get; private set; }

    public void Place()
    {
        if (IsPlaced)
        {
            throw new InvalidOperationException("Order has already been placed.");
        }

        RaiseEvent(EventData.Create("OrderPlaced", new OrderPlaced(Id)));
    }

    protected override void ApplyEvent(string eventType, int eventVersion, JsonElement data, JsonElement? metadata)
    {
        if (eventType != "OrderPlaced" || eventVersion != 1)
        {
            throw new InvalidOperationException($"Unsupported event '{eventType}' version {eventVersion}.");
        }

        OrderPlaced orderPlaced = data.Deserialize<OrderPlaced>()!;
        IsPlaced = orderPlaced.OrderId == Id;
    }
}

internal sealed class FlakyOutboxPublisher : IOutboxMessagePublisher
{
    public int CallCount { get; private set; }

    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        CallCount++;
        if (CallCount == 1)
        {
            throw new InvalidOperationException("Temporary publish failure.");
        }

        return Task.CompletedTask;
    }
}

public sealed class PostgreSqlEventStoreFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("event_store_tests")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();
    private NpgsqlDataSource _dataSource;

    public PostgreSqlEventStore EventStore { get; private set; }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        _dataSource = NpgsqlDataSource.Create(_container.GetConnectionString());
        EventStore = new PostgreSqlEventStore(_dataSource);
        await EventStore.InitializeAsync();
    }

    public async Task ResetAsync()
    {
        await using NpgsqlCommand command = _dataSource.CreateCommand();
        command.CommandText = "TRUNCATE TABLE klab_event_store_outbox, klab_event_store_events";
        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        if (_dataSource is not null)
        {
            await _dataSource.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}
