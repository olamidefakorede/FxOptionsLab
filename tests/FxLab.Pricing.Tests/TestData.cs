using FxLab.Domain;

namespace FxLab.Pricing.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    /// <summary>A valid vanilla option; the notional is 1,000,000 of the pair's base currency.</summary>
    public static VanillaOption Vanilla(
        string pair = "EURUSD",
        OptionType type = OptionType.Call,
        decimal strike = 1.10m,
        int expiryDays = 30,
        Direction direction = Direction.Buy)
    {
        var currencyPair = CurrencyPair.Parse(pair);

        return VanillaOption.Create(
            currencyPair,
            type,
            strike,
            Now.AddDays(expiryDays),
            new Money(1_000_000m, currencyPair.Base),
            direction,
            Now).Value;
    }
}

/// <summary>An option kind no model is expected to support.</summary>
internal sealed class UnsupportedOption : IOption
{
    public CurrencyPair Pair => CurrencyPair.Parse("EURUSD");

    public OptionType Type => OptionType.Call;

    public decimal Strike => 1.10m;

    public DateTimeOffset Expiry => new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public Money Notional => new(1m, new Currency("EUR"));

    public Direction Direction => Direction.Buy;
}

/// <summary>A stand-in model that returns a fixed price, for testing registries and the engine.</summary>
internal sealed class StubModel(string name, double price = 1.0, bool supports = true) : IPricingModel
{
    public string Name { get; } = name;

    public bool Supports(IOption option) => supports;

    public PricingResult Calculate(in PricingInput input) => new(price, 0.0, 0.0, 0.0, 0.0);
}