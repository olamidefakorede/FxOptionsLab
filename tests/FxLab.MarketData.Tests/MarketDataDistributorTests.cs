using FxLab.MarketData;

namespace FxLab.MarketData.Tests;

public class MarketDataDistributorTests
{
    [Fact]
    public async Task WriteAsync_RejectsADefaultTick()
    {
        await using var distributor = new MarketDataDistributor();

        Assert.Throws<ArgumentException>(() => distributor.WriteAsync(default));
    }

    [Fact]
    public async Task Subscribe_FiltersPairsAndUpdatesTheLatestSnapshot()
    {
        await using var distributor = new MarketDataDistributor();
        await using var subscription = distributor.Subscribe(new[] { MarketDataTestData.EurUsd });
        var readTask = ReadOneAsync(subscription);

        await distributor.WriteAsync(MarketDataTestData.TickAt(pair: MarketDataTestData.GbpUsd));
        var expected = MarketDataTestData.TickAt(
            timestamp: MarketDataTestData.Start.AddSeconds(1));
        await distributor.WriteAsync(expected);

        var received = await readTask.WaitAsync(TimeSpan.FromSeconds(2));
        var snapshot = distributor.GetSnapshot();

        Assert.Equal(expected, received);
        Assert.Equal(expected, snapshot.Spots[MarketDataTestData.EurUsd]);
        Assert.Equal(MarketDataTestData.GbpUsd, snapshot.Spots[MarketDataTestData.GbpUsd].Pair);
        Assert.Equal(expected.Timestamp, snapshot.AsOf);
        Assert.Equal(2, distributor.Metrics.TicksIn);
    }

    [Fact]
    public async Task SlowSubscriber_DropsOldTicksWithoutBlockingFastSubscriber()
    {
        var metrics = new MarketDataMetrics();
        await using var distributor = new MarketDataDistributor(
            metrics: metrics,
            inboundCapacity: 32,
            subscriberCapacity: 4);
        await using var slow = distributor.Subscribe(new[] { MarketDataTestData.EurUsd });
        await using var fast = distributor.Subscribe(new[] { MarketDataTestData.EurUsd });
        var lastTimestamp = MarketDataTestData.Start.AddTicks(1000);
        var fastReader = ReadThroughAsync(fast, lastTimestamp);

        for (var index = 1; index <= 1000; index++)
        {
            await distributor.WriteAsync(MarketDataTestData.TickAt(
                timestamp: MarketDataTestData.Start.AddTicks(index)));
        }

        var last = await fastReader.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal(lastTimestamp, last.Timestamp);
        Assert.Equal(1000, metrics.TicksIn);
        Assert.True(metrics.TicksDropped >= 996, $"Expected slow-reader drops; actual count was {metrics.TicksDropped}.");
        Assert.Equal(last, distributor.GetSnapshot().Spots[MarketDataTestData.EurUsd]);
    }

    [Fact]
    public async Task DisposingDistributor_CompletesSubscriptionsAndRejectsNewWrites()
    {
        var distributor = new MarketDataDistributor();
        var subscription = distributor.Subscribe(new[] { MarketDataTestData.EurUsd });
        var reader = ReadToEndAsync(subscription);
        await distributor.WriteAsync(MarketDataTestData.TickAt());

        await distributor.DisposeAsync();

        Assert.True(distributor.Completion.IsCompleted);
        Assert.True(await reader.WaitAsync(TimeSpan.FromSeconds(2)));
        await Assert.ThrowsAsync<ObjectDisposedException>(
            async () => await distributor.WriteAsync(MarketDataTestData.TickAt()));
        await subscription.DisposeAsync();
    }

    [Fact]
    public async Task CancelledReader_UnsubscribesAndCompletesItsEnumeration()
    {
        await using var distributor = new MarketDataDistributor();
        var subscription = distributor.Subscribe(new[] { MarketDataTestData.EurUsd });
        using var cancellation = new CancellationTokenSource();
        var readTask = ReadOneAsync(subscription, cancellation.Token);
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => readTask);
        await distributor.WriteAsync(MarketDataTestData.TickAt());
        await distributor.DisposeAsync();
        Assert.Equal(1, distributor.Metrics.TicksIn);
        await subscription.DisposeAsync();
    }

    private static async Task<Tick> ReadOneAsync(
        IMarketDataSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        await foreach (var tick in subscription.ReadAllAsync(cancellationToken))
        {
            return tick;
        }

        throw new InvalidOperationException("Subscription completed before a tick arrived.");
    }

    private static async Task<Tick> ReadThroughAsync(
        IMarketDataSubscription subscription,
        DateTimeOffset targetTimestamp)
    {
        await foreach (var tick in subscription.ReadAllAsync())
        {
            if (tick.Timestamp >= targetTimestamp)
            {
                return tick;
            }
        }

        throw new InvalidOperationException("Subscription completed before reaching the target tick.");
    }

    private static async Task<bool> ReadToEndAsync(IMarketDataSubscription subscription)
    {
        await foreach (var _ in subscription.ReadAllAsync())
        {
        }

        return true;
    }
}