namespace FxLab.MarketData;

/// <summary>Read-only market-feed counters.</summary>
public interface IMetrics
{
    long TicksIn { get; }

    long TicksDropped { get; }
}