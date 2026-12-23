using System.Collections.Concurrent;

using FxLab.MarketData;

namespace FxLab.MarketData.Tests;

public class SnapshotCacheTests
{
    [Fact]
    public void Update_KeepsTheNewestTickAndBuildsAnImmutableSnapshot()
    {
        var cache = new SnapshotCache();
        var earlier = MarketDataTestData.TickAt(timestamp: MarketDataTestData.Start);
        var later = MarketDataTestData.TickAt(
            timestamp: MarketDataTestData.Start.AddSeconds(1),
            mid: 1.20m);

        cache.Update(later);
        cache.Update(earlier);
        var snapshot = cache.GetSnapshot();

        Assert.True(cache.TryGet(MarketDataTestData.EurUsd, out var latest));
        Assert.Equal(later, latest);
        Assert.Equal(later.Timestamp, snapshot.AsOf);
        Assert.Equal(later, snapshot.Spots[MarketDataTestData.EurUsd]);
    }

    [Fact]
    public void ConcurrentReadersAndWriters_KeepAValidLatestSnapshot()
    {
        var cache = new SnapshotCache();
        var failures = new ConcurrentQueue<Exception>();
        const int TickCount = 20_000;

        Parallel.For(0, TickCount, index =>
        {
            try
            {
                cache.Update(MarketDataTestData.TickAt(
                    timestamp: MarketDataTestData.Start.AddTicks(index + 1),
                    mid: 1.0m + index / 1_000_000m));

                if (cache.TryGet(MarketDataTestData.EurUsd, out var tick) && tick.Bid <= 0m)
                {
                    throw new InvalidOperationException("Cache returned an invalid tick.");
                }

                var snapshot = cache.GetSnapshot();
                if (snapshot.Spots.Count > 1)
                {
                    throw new InvalidOperationException("Cache accumulated duplicate pair entries.");
                }
            }
            catch (Exception exception)
            {
                failures.Enqueue(exception);
            }
        });

        Assert.Empty(failures);
        Assert.True(cache.TryGet(MarketDataTestData.EurUsd, out var latest));
        Assert.Equal(MarketDataTestData.Start.AddTicks(TickCount), latest.Timestamp);
    }
}