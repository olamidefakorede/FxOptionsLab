namespace FxLab.Domain;

public interface IOption
{
    CurrencyPair Pair { get; }
    OptionType Type { get; }
    decimal Strike { get; }
    DateTimeOffset Expiry { get; }
    Money Notional { get; } // in the base currency of Pair
    Direction Direction { get; }

}