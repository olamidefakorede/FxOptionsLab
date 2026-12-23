namespace FxLab.MarketData;

/// <summary>A bounded asynchronous stream of ticks, removed from the feed when disposed.</summary>
public interface IMarketDataSubscription : IAsyncDisposable
{
    IAsyncEnumerable<Tick> ReadAllAsync(CancellationToken cancellationToken = default);
}