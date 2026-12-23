using FxLab.Domain;

namespace FxLab.MarketData;

/// <summary>Thread-safe access to the most recently observed tick for each pair.</summary>
public interface ISnapshotCache
{
    bool TryGet(CurrencyPair pair, out Tick tick);

    MarketSnapshot GetSnapshot();

    void Update(Tick tick);
}