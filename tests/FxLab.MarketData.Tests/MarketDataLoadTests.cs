using System.Diagnostics;

using FxLab.MarketData;

using Xunit.Abstractions;

namespace FxLab.MarketData.Tests;

public class MarketDataLoadTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Distributor_HandlesTenThousandTicksPerSecondAcrossTenSubscribers()
    {
        const int WarmupTicks = 2_000;
        const int MeasuredTicks = 100_000;
        const int SubscriberCapacity = 64;

        var metrics = new MarketDataMetrics();
        await using var distributor = new MarketDataDistributor(
            metrics: metrics,
            inboundCapacity: 1024,
            subscriberCapacity: SubscriberCapacity);
        var subscriptions = Enumerable.Range(0, 10)
            .Select(_ => distributor.Subscribe(new[] { MarketDataTestData.EurUsd }))
            .ToArray();

        await PublishRangeAsync(distributor, 0, WarmupTicks);
        await WaitForTicksAsync(metrics, WarmupTicks);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var memoryBefore = GC.GetTotalMemory(forceFullCollection: true);

        var stopwatch = Stopwatch.StartNew();
        await PublishRangeAsync(distributor, WarmupTicks, MeasuredTicks);
        await WaitForTicksAsync(metrics, WarmupTicks + MeasuredTicks);
        stopwatch.Stop();

        var throughput = MeasuredTicks / stopwatch.Elapsed.TotalSeconds;
        var memoryAfter = GC.GetTotalMemory(forceFullCollection: true);
        var minimumDrops = (long)10 * (WarmupTicks + MeasuredTicks - SubscriberCapacity);

        output.WriteLine(
            $"{throughput:N0} ticks/sec; {memoryAfter - memoryBefore:N0} bytes retained; " +
            $"{metrics.TicksDropped:N0} ticks dropped.");

        Assert.True(
            throughput >= 10_000,
            $"Expected at least 10,000 ticks/sec across ten subscribers, got {throughput:N0}.");
        Assert.Equal(WarmupTicks + MeasuredTicks, metrics.TicksIn);
        Assert.True(metrics.TicksDropped >= minimumDrops);
        Assert.Single(distributor.GetSnapshot().Spots);
        Assert.True(
            memoryAfter - memoryBefore <= 4_000_000,
            $"Expected retained memory to remain bounded; grew by {memoryAfter - memoryBefore:N0} bytes.");

        foreach (var subscription in subscriptions)
        {
            await subscription.DisposeAsync();
        }
    }

    private static async Task PublishRangeAsync(
        MarketDataDistributor distributor,
        int start,
        int count)
    {
        for (var index = start; index < start + count; index++)
        {
            await distributor.WriteAsync(MarketDataTestData.TickAt(
                timestamp: MarketDataTestData.Start.AddTicks(index + 1)));
        }
    }

    private static async Task WaitForTicksAsync(MarketDataMetrics metrics, long expected)
    {
        var stopwatch = Stopwatch.StartNew();
        while (metrics.TicksIn < expected && stopwatch.Elapsed < TimeSpan.FromSeconds(10))
        {
            await Task.Delay(1);
        }

        Assert.Equal(expected, metrics.TicksIn);
    }
}