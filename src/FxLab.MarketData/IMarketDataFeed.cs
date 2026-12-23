using FxLab.Domain;

namespace FxLab.MarketData;

/// <summary>Provides filtered tick subscriptions and the current market snapshot.</summary>
public interface IMarketDataFeed
{
    IMarketDataSubscription Subscribe(IReadOnlyCollection<CurrencyPair> pairs);

    MarketSnapshot GetSnapshot();
}