using FxLab.Domain;
using FxLab.MarketData;

namespace FxLab.MarketData.Tests;

public class MarketDataTypeTests
{
    [Fact]
    public void Tick_IsImmutableAndCalculatesMid()
    {
        var tick = MarketDataTestData.TickAt(mid: 1.10m);

        Assert.Equal(MarketDataTestData.EurUsd, tick.Pair);
        Assert.Equal(1.0999m, tick.Bid);
        Assert.Equal(1.1001m, tick.Ask);
        Assert.Equal(1.10m, tick.Mid);
        Assert.Equal(MarketDataTestData.Start, tick.Timestamp);
    }

    [Fact]
    public void Tick_RejectsAnAskBelowBid()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Tick(MarketDataTestData.EurUsd, 1.2m, 1.1m, MarketDataTestData.Start));
    }

    [Fact]
    public void MarketSnapshot_CopiesItsInputDictionary()
    {
        var spots = new Dictionary<CurrencyPair, Tick>
        {
            [MarketDataTestData.EurUsd] = MarketDataTestData.TickAt(),
        };

        var snapshot = new MarketSnapshot(spots, MarketDataTestData.Start);
        spots.Clear();

        Assert.Single(snapshot.Spots);
        Assert.True(snapshot.Spots.ContainsKey(MarketDataTestData.EurUsd));
        Assert.Equal(MarketDataTestData.Start, snapshot.AsOf);
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<CurrencyPair, Tick>)snapshot.Spots).Clear());
    }

    [Fact]
    public void SeededRandomSource_RepeatsTheSameNormalSequence()
    {
        var first = new SeededRandomSource(1234);
        var second = new SeededRandomSource(1234);

        var firstSamples = Enumerable.Range(0, 20).Select(_ => first.NextStandardNormal()).ToArray();
        var secondSamples = Enumerable.Range(0, 20).Select(_ => second.NextStandardNormal()).ToArray();

        Assert.Equal(firstSamples, secondSamples);
        Assert.All(firstSamples, sample => Assert.True(double.IsFinite(sample)));
    }
}