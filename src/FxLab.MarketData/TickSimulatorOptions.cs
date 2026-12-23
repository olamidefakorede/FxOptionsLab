namespace FxLab.MarketData;

/// <summary>Configuration for the seeded geometric-Brownian-motion tick simulator.</summary>
public sealed record TickSimulatorOptions(
    TimeSpan TickInterval,
    IReadOnlyList<SimulatedPair> Pairs,
    int Seed = 1,
    decimal SpreadFraction = 0.0001m);