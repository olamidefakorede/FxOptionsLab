using System.Collections.ObjectModel;

using FxLab.Domain;

namespace FxLab.MarketData;

/// <summary>An immutable point-in-time copy of the latest ticks by pair.</summary>
public sealed record MarketSnapshot
{
    public MarketSnapshot(IReadOnlyDictionary<CurrencyPair, Tick> spots, DateTimeOffset asOf)
    {
        ArgumentNullException.ThrowIfNull(spots);

        Spots = new ReadOnlyDictionary<CurrencyPair, Tick>(new Dictionary<CurrencyPair, Tick>(spots));
        AsOf = asOf;
    }

    public IReadOnlyDictionary<CurrencyPair, Tick> Spots { get; }
    public DateTimeOffset AsOf { get; }
}