namespace FxLab.MarketData;

/// <summary>A synchronous event-based alternative to the bounded channel feed.</summary>
public sealed class EventMarketDataFeed
{
    public event Action<Tick>? TickPublished;

    public void Publish(Tick tick) => TickPublished?.Invoke(tick);
}