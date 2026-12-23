using FxLab.Domain;
using FxLab.MarketData;

namespace FxLab.MarketData.Tests;

internal static class MarketDataTestData
{
    public static readonly DateTimeOffset Start = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
    public static readonly CurrencyPair EurUsd = CurrencyPair.Parse("EURUSD");
    public static readonly CurrencyPair GbpUsd = CurrencyPair.Parse("GBPUSD");

    public static Tick TickAt(
        CurrencyPair? pair = null,
        DateTimeOffset? timestamp = null,
        decimal mid = 1.10m) =>
        new(pair ?? EurUsd, mid - 0.0001m, mid + 0.0001m, timestamp ?? Start);

    public static SimulatedPair SimulatedEurUsd(
        decimal initialMid = 1.10m,
        double drift = 0.02,
        double volatility = 0.15) =>
        new(EurUsd, initialMid, drift, volatility);
}