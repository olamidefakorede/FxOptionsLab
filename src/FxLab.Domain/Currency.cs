namespace FxLab.Domain;

public readonly record struct Currency
{
    private static readonly HashSet<string> Supported = new(StringComparer.Ordinal)
    {
        "USD", "EUR", "GBP", "JPY", "CHF", "AUD", "CAD", "NZD"
    };

    public string Code { get; }

    public Currency(string code)
    {
        ArgumentNullException.ThrowIfNull(code);

        var normalised = code.Trim().ToUpperInvariant();

        if (!Supported.Contains(normalised))
        {
            throw new ArgumentException($"Unsupported currency code '{code}' .", nameof(code));
        }

        Code = normalised;
    }

    public static bool TryParse(string? code, out Currency currency)
    {
        var normalised = code?.Trim().ToUpperInvariant();

        if (normalised is not null && Supported.Contains(normalised))
        {
            currency = new Currency(normalised);
            return true;
        }

        currency = default;
        return false;
    }
}