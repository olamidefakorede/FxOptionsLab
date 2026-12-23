using System.Collections.Concurrent;

using FxLab.Domain;

namespace FxLab.MarketData;

/// <summary>Stores the latest tick per pair using a concurrent dictionary.</summary>
public sealed class SnapshotCache : ISnapshotCache
{
    private readonly ConcurrentDictionary<CurrencyPair, Tick> _latest = new();

    public bool TryGet(CurrencyPair pair, out Tick tick) =>
        _latest.TryGetValue(pair, out tick);

    public MarketSnapshot GetSnapshot()
    {
        var snapshot = _latest.ToDictionary();
        var asOf = snapshot.Count == 0
            ? DateTimeOffset.MinValue
            : snapshot.Values.Max(tick => tick.Timestamp);

        return new MarketSnapshot(snapshot, asOf);
    }

    public void Update(Tick tick)
    {
        if (tick.Pair == default)
        {
            throw new ArgumentException("A valid tick is required.", nameof(tick));
        }

        while (true)
        {
            if (_latest.TryGetValue(tick.Pair, out var current))
            {
                if (current.Timestamp >= tick.Timestamp)
                {
                    return;
                }

                if (_latest.TryUpdate(tick.Pair, tick, current))
                {
                    return;
                }
            }
            else if (_latest.TryAdd(tick.Pair, tick))
            {
                return;
            }
        }
    }
}