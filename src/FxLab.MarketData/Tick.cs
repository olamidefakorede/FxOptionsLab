using FxLab.Domain;

namespace FxLab.MarketData;

/// <summary>An immutable bid/ask update for one FX pair.</summary>
public readonly record struct Tick
{
    public Tick(CurrencyPair pair, decimal bid, decimal ask, DateTimeOffset timestamp)
    {
        if (pair == default)
        {
            throw new ArgumentException("A valid currency pair is required.", nameof(pair));
        }

        if (bid <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(bid), "Bid must be greater than zero.");
        }

        if (ask < bid)
        {
            throw new ArgumentOutOfRangeException(nameof(ask), "Ask must be greater than or equal to bid.");
        }

        Pair = pair;
        Bid = bid;
        Ask = ask;
        Timestamp = timestamp;
    }

    public CurrencyPair Pair { get; }
    public decimal Bid { get; }
    public decimal Ask { get; }
    public DateTimeOffset Timestamp { get; }
    public decimal Mid => Bid + ((Ask - Bid) / 2m);
}