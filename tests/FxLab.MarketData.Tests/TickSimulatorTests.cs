using System.Threading.Channels;

using FxLab.MarketData;

using Microsoft.Extensions.Time.Testing;

namespace FxLab.MarketData.Tests;

public class TickSimulatorTests
{
    [Fact]
    public async Task FixedSeedAndClock_ReproduceTheSameTickSeries()
    {
        var first = await SimulateAsync(seed: 812);
        var second = await SimulateAsync(seed: 812);

        Assert.Equal(first, second);
        Assert.Equal(5, first.Length);
        Assert.All(first, tick => Assert.True(tick.Bid > 0m && tick.Ask >= tick.Bid));
    }

    [Fact]
    public async Task Simulator_ProducesOneTickPerConfiguredPairPerInterval()
    {
        var clock = new FakeTimeProvider(MarketDataTestData.Start);
        var output = Channel.CreateUnbounded<Tick>();
        var options = new TickSimulatorOptions(
            TimeSpan.FromSeconds(1),
            new[]
            {
                MarketDataTestData.SimulatedEurUsd(),
                new SimulatedPair(MarketDataTestData.GbpUsd, 1.25m, 0.01, 0.10),
            },
            Seed: 1);
        await using var simulator = new TickSimulator(
            options,
            (tick, token) => output.Writer.WriteAsync(tick, token),
            timeProvider: clock);

        await simulator.StartAsync();
        clock.Advance(TimeSpan.FromSeconds(1));

        var first = await output.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
        var second = await output.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(
            new[] { MarketDataTestData.EurUsd, MarketDataTestData.GbpUsd },
            new[] { first.Pair, second.Pair });
        Assert.Equal(clock.GetUtcNow(), first.Timestamp);
        Assert.Equal(first.Timestamp, second.Timestamp);
    }

    [Fact]
    public async Task DisposeAsync_CancelsThePeriodicLoopAndCompletesIt()
    {
        var clock = new FakeTimeProvider(MarketDataTestData.Start);
        var output = Channel.CreateUnbounded<Tick>();
        var simulator = new TickSimulator(
            new TickSimulatorOptions(TimeSpan.FromSeconds(1), new[] { MarketDataTestData.SimulatedEurUsd() }),
            (tick, token) => output.Writer.WriteAsync(tick, token),
            timeProvider: clock);

        await simulator.StartAsync();
        await simulator.DisposeAsync();

        Assert.True(simulator.Completion.IsCompleted);
        Assert.False(output.Reader.TryRead(out _));
    }

    [Fact]
    public async Task StartAsync_ExternalCancellationStopsTheLoop()
    {
        var clock = new FakeTimeProvider(MarketDataTestData.Start);
        var output = Channel.CreateUnbounded<Tick>();
        using var cancellation = new CancellationTokenSource();
        await using var simulator = new TickSimulator(
            new TickSimulatorOptions(TimeSpan.FromSeconds(1), new[] { MarketDataTestData.SimulatedEurUsd() }),
            (tick, token) => output.Writer.WriteAsync(tick, token),
            timeProvider: clock);

        await simulator.StartAsync(cancellation.Token);
        cancellation.Cancel();
        await simulator.Completion.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.True(simulator.Completion.IsCompleted);
        Assert.False(output.Reader.TryRead(out _));
    }

    private static async Task<Tick[]> SimulateAsync(int seed)
    {
        var clock = new FakeTimeProvider(MarketDataTestData.Start);
        var output = Channel.CreateUnbounded<Tick>();
        var interval = TimeSpan.FromSeconds(1);
        await using var simulator = new TickSimulator(
            new TickSimulatorOptions(interval, new[] { MarketDataTestData.SimulatedEurUsd() }, Seed: seed),
            (tick, token) => output.Writer.WriteAsync(tick, token),
            timeProvider: clock);
        await simulator.StartAsync();

        var ticks = new Tick[5];
        for (var index = 0; index < ticks.Length; index++)
        {
            clock.Advance(interval);
            ticks[index] = await output.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
        }

        return ticks;
    }
}