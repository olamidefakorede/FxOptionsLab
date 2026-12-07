namespace FxLab.Domain;

public readonly record struct CurrencyPair(Currency Base, Currency Quote)
{
    public static CurrencyPair Parse(string text)
    {
        if (!TryParse(text, out var pair))
        {
            throw new FormatException($"'{text}' is not a valid currency pair.");
        }

        return pair;
    }

    public static bool TryParse(string? text, out CurrencyPair pair)
    {
        pair = default;

        var trimmed = text?.Trim();
        if (trimmed is null || trimmed.Length != 6)
        {
            return false;
        }

        if (!Currency.TryParse(trimmed[..3], out var baseCurrency) ||
            !Currency.TryParse(trimmed[3..], out var quoteCurrency))
        {
            return false;
        }

        if (baseCurrency == quoteCurrency)
        {
            return false;
        }

        pair = new CurrencyPair(baseCurrency, quoteCurrency);
        return true;
    }

    public override string ToString() => $"{Base.Code}{Quote.Code}";
}