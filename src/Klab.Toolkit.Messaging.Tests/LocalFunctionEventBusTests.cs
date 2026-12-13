using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Klab.Toolkit.Results;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Klab.Toolkit.Messaging.Tests;

public class LocalFunctionEventBusTests
{
    private readonly IMediator _eventBus;
    private int _counter;

    public LocalFunctionEventBusTests()
    {
        IHost host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddMessagingModule();
            })
            .Build();

        _eventBus = host.Services.GetRequiredService<IMediator>();
        host.Start();
    }

    [Fact]
    public async Task SimpleEventPublishTest()
    {
        // arrange
        _eventBus.Subscribe<TestEvent1>(IncreaseCounterAsync);

        // act
        await _eventBus.PublishAsync(new TestEvent1());
        await Task.Delay(1000); // to be processed

        // assert
        _counter.Should().Be(1);
        _eventBus.GetLocalEventHandlers().Count.Should().Be(1);
        _eventBus.GetLocalEventHandlers().First().Value.Count.Should().Be(1);
    }

    [Fact]
    public async Task PublishAndWaitAsync_WaitsForLocalHandlers()
    {
        _eventBus.Subscribe<TestEvent1>(IncreaseCounterAsync);

        Result result = await _eventBus.PublishAndWaitAsync(new TestEvent1());

        result.IsSuccess.Should().BeTrue();
        _counter.Should().Be(1);
    }

    [Fact]
    public async Task SubscribeUnsubscribeTest()
    {
        // arrange
        _eventBus.Subscribe<TestEvent1>(IncreaseCounterAsync);

        // act
        await _eventBus.PublishAsync(new TestEvent1());
        await Task.Delay(1000); // to be processed

        // assert
        _counter.Should().Be(1);

        // act
        _eventBus.Unsubscribe<TestEvent1>(IncreaseCounterAsync);
        await _eventBus.PublishAsync(new TestEvent1());
        await Task.Delay(1000); // to be processed

        // assert
        _counter.Should().Be(1);
    }

    [Fact]
    public async Task Subscribe_ShouldRegisterTwoDifferentMethods()
    {
        // arrange
        _eventBus.Subscribe<TestEvent1>(IncreaseCounterAsync);
        _eventBus.Subscribe<TestEvent1>(IncreaseCounterAsync2);

        // act
        await _eventBus.PublishAsync(new TestEvent1());
        await Task.Delay(1000); // to be processed
        _eventBus.Unsubscribe<TestEvent1>(IncreaseCounterAsync);
        _eventBus.Unsubscribe<TestEvent1>(IncreaseCounterAsync2);

        // assert
        _counter.Should().Be(3);
        _eventBus.GetLocalEventHandlers().Count.Should().Be(1);
        _eventBus.GetLocalEventHandlers().First().Value.Count.Should().Be(0);
    }

    [Fact]
    public async Task Subscribe_ShouldRegisterSameMethodOnce_WhenSubscribeCalledTwice()
    {
        // arrange
        _eventBus.Subscribe<TestEvent1>(IncreaseCounterAsync);
        _eventBus.Subscribe<TestEvent1>(IncreaseCounterAsync);

        // act
        await _eventBus.PublishAsync(new TestEvent1());
        await _eventBus.PublishAsync(new TestEvent1());
        await Task.Delay(1000); // to be processed

        _eventBus.Unsubscribe<TestEvent1>(IncreaseCounterAsync);
        _eventBus.Unsubscribe<TestEvent1>(IncreaseCounterAsync);

        // assert
        _counter.Should().Be(2);
    }

    private Task<Result> IncreaseCounterAsync(TestEvent1 @event, CancellationToken cancellationToken)
    {
        _counter++;
        Result res = Result.Success();
        return Task.FromResult(res);
    }

    private Task<Result> IncreaseCounterAsync2(TestEvent1 @event, CancellationToken cancellationToken)
    {
        _counter += 2;
        Result res = Result.Success();
        return Task.FromResult(res);
    }
}
