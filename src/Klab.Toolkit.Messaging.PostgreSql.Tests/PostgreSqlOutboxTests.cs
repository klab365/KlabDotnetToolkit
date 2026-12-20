using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Klab.Toolkit.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;
using Xunit;

namespace Klab.Toolkit.Messaging.PostgreSql.Tests;

public sealed class PostgreSqlOutboxTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine").Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    [Fact]
    public async Task OutboxEvent_IsPersistedAndCompleted()
    {
        ServiceCollection services = new();
        services.AddDbContext<TestDbContext>(options => options.UseNpgsql(_container.GetConnectionString()));
        services.AddKlabToolkitMessaging();
        services.AddKlabToolkitPostgresOutbox<TestDbContext>(options =>
        {
            options.LockDuration = TimeSpan.FromMilliseconds(300);
            options.CleanupInterval = TimeSpan.FromMilliseconds(25);
            options.ProcessedMessageRetention = TimeSpan.Zero;
        });
        await using ServiceProvider provider = services.BuildServiceProvider();
        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        TestDbContext context = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        await context.Database.EnsureCreatedAsync();

        DateTime createdAt = DateTime.UtcNow.AddMinutes(-5);
        TestEvent expected = new(Guid.NewGuid()) { CreatedAt = createdAt };
        OutboxMessage poisonMessage = new()
        {
            Id = Guid.NewGuid(),
            EventType = typeof(TestEvent).AssemblyQualifiedName,
            Payload = "not-json",
            CreatedAt = DateTime.UtcNow.AddMinutes(-10),
            Status = "Pending"
        };
        context.Set<OutboxMessage>().Add(poisonMessage);
        context.AddOutboxEvent(expected);
        await context.SaveChangesAsync();

        IEventQueue queue = provider.GetRequiredService<IEventQueue>();
        using CancellationTokenSource cancellation = new(TimeSpan.FromSeconds(10));
        await using IAsyncEnumerator<EventBase> events = queue.DequeueAsync(cancellation.Token).GetAsyncEnumerator(cancellation.Token);
        (await events.MoveNextAsync()).Should().BeTrue();
        EventBase actual = events.Current;
        await Task.Delay(TimeSpan.FromMilliseconds(700), cancellation.Token);
        context.ChangeTracker.Clear();
        OutboxMessage renewedMessage = await context.Set<OutboxMessage>().SingleAsync(message => message.Id == expected.Id);
        renewedMessage.LockedUntil.Should().BeAfter(DateTime.UtcNow);

        using CancellationTokenSource competingCancellation = new(TimeSpan.FromMilliseconds(100));
        await using IAsyncEnumerator<EventBase> competingEvents = queue.DequeueAsync(competingCancellation.Token).GetAsyncEnumerator(competingCancellation.Token);
        Func<Task> moveNext = async () =>
        {
            await competingEvents.MoveNextAsync();
        };
        await moveNext.Should().ThrowAsync<OperationCanceledException>();

        context.ChangeTracker.Clear();
        OutboxMessage claimedMessage = await context.Set<OutboxMessage>().SingleAsync(message => message.Id == expected.Id);
        Guid currentLeaseId = claimedMessage.LeaseId!.Value;
        Guid newerLeaseId = Guid.NewGuid();
        await context.Set<OutboxMessage>()
            .Where(message => message.Id == expected.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(message => message.LeaseId, newerLeaseId));
        await queue.CompleteAsync(actual, cancellation.Token);
        context.ChangeTracker.Clear();
        OutboxMessage stillClaimed = await context.Set<OutboxMessage>().SingleAsync(message => message.Id == expected.Id);
        stillClaimed.Status.Should().Be("Processing");
        stillClaimed.LeaseId.Should().Be(newerLeaseId);

        await context.Set<OutboxMessage>()
            .Where(message => message.Id == expected.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(message => message.LeaseId, currentLeaseId));
        await queue.CompleteAsync(actual, cancellation.Token);

        actual.Should().BeOfType<TestEvent>().Which.Id.Should().Be(expected.Id);
        actual.IdempotencyKey.Should().Be(expected.IdempotencyKey);
        actual.CreatedAt.Should().Be(createdAt);
        context.ChangeTracker.Clear();
        (await context.Set<OutboxMessage>().SingleAsync(message => message.Id == expected.Id)).Status.Should().Be("Processed");
        (await context.Set<OutboxMessage>().SingleAsync(message => message.Id == poisonMessage.Id)).Status.Should().Be("Failed");

        await Task.Delay(TimeSpan.FromMilliseconds(50), cancellation.Token);
        using CancellationTokenSource cleanupCancellation = new(TimeSpan.FromMilliseconds(100));
        await using IAsyncEnumerator<EventBase> cleanupEvents = queue.DequeueAsync(cleanupCancellation.Token).GetAsyncEnumerator(cleanupCancellation.Token);
        Func<Task> cleanupMoveNext = async () =>
        {
            await cleanupEvents.MoveNextAsync();
        };
        await cleanupMoveNext.Should().ThrowAsync<OperationCanceledException>();
        context.ChangeTracker.Clear();
        (await context.Set<OutboxMessage>().AnyAsync(message => message.Id == expected.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Inbox_DeduplicatesSuccessfulHandlerTransactions()
    {
        ServiceCollection services = new();
        services.AddDbContext<TestDbContext>(options => options.UseNpgsql(_container.GetConnectionString()));
        services.AddKlabToolkitMessaging();
        services.AddKlabToolkitPostgresOutbox<TestDbContext>();
        await using ServiceProvider provider = services.BuildServiceProvider();
        await using AsyncServiceScope scope = provider.CreateAsyncScope();
        TestDbContext context = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        await context.Database.EnsureCreatedAsync();
        IEventHandlerInbox inbox = scope.ServiceProvider.GetRequiredService<IEventHandlerInbox>();
        TestEvent @event = new(Guid.NewGuid());
        int handlerCalls = 0;

        async Task<Result[]> ProcessHandler(CancellationToken cancellationToken)
        {
            handlerCalls++;
            context.AddOutboxEvent(new TestEvent(Guid.NewGuid()));
            await context.SaveChangesAsync(cancellationToken);
            return [Result.Success()];
        }

        await inbox.ProcessAsync(@event, ProcessHandler);
        await using AsyncServiceScope duplicateScope = provider.CreateAsyncScope();
        IEventHandlerInbox duplicateInbox = duplicateScope.ServiceProvider.GetRequiredService<IEventHandlerInbox>();
        await duplicateInbox.ProcessAsync(@event, ProcessHandler);

        handlerCalls.Should().Be(1);
        context.ChangeTracker.Clear();
        (await context.Set<InboxMessage>().CountAsync()).Should().Be(1);
        (await context.Set<OutboxMessage>().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task MessagingProcessor_UsesTransactionalInboxForRegisteredHandlers()
    {
        IHost host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddDbContext<TestDbContext>(options => options.UseNpgsql(_container.GetConnectionString()));
                services.AddKlabToolkitMessaging();
                services.AddEventHandler<InboxTestEvent, InboxTestHandler>(ServiceLifetime.Scoped);
                services.AddKlabToolkitPostgresOutbox<TestDbContext>();
            })
            .Build();
        using (host)
        {
            await using (AsyncServiceScope scope = host.Services.CreateAsyncScope())
            {
                TestDbContext context = scope.ServiceProvider.GetRequiredService<TestDbContext>();
                await context.Database.EnsureCreatedAsync();
                context.AddOutboxEvent(new InboxTestEvent(Guid.NewGuid(), "shared-key"));
                context.AddOutboxEvent(new InboxTestEvent(Guid.NewGuid(), "shared-key"));
                await context.SaveChangesAsync();
            }

            await host.StartAsync();
            using CancellationTokenSource cancellation = new(TimeSpan.FromSeconds(10));
            await using AsyncServiceScope resultScope = host.Services.CreateAsyncScope();
            TestDbContext resultContext = resultScope.ServiceProvider.GetRequiredService<TestDbContext>();
            while (await resultContext.Set<OutboxMessage>().CountAsync(message => message.Status == "Processed") < 2)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(50), cancellation.Token);
            }

            (await resultContext.Set<HandlerEffect>().CountAsync()).Should().Be(1);
            (await resultContext.Set<InboxMessage>().CountAsync()).Should().Be(1);
            await host.StopAsync(cancellation.Token);
        }
    }

    private sealed class InboxTestHandler : IEventHandler<InboxTestEvent>
    {
        private readonly TestDbContext _context;

        public InboxTestHandler(TestDbContext context)
        {
            _context = context;
        }

        public async Task<Result> Handle(InboxTestEvent notification, CancellationToken cancellationToken)
        {
            _context.Set<HandlerEffect>().Add(new HandlerEffect { IdempotencyKey = notification.IdempotencyKey });
            await _context.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
    }

    private sealed record InboxTestEvent(Guid Value, string IdempotencyKeyValue) : EventBase
    {
        public override string IdempotencyKey => IdempotencyKeyValue;
    }

    private sealed class HandlerEffect
    {
        public int Id { get; set; }

        public string IdempotencyKey { get; set; } = string.Empty;
    }

    private sealed class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options)
            : base(options)
        {
        }

        public DbSet<HandlerEffect> HandlerEffects => Set<HandlerEffect>();
    }

    private sealed record TestEvent(Guid Value) : EventBase;
}
