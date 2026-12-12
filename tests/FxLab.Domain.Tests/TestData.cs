namespace FxLab.Domain.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    public static VanillaOption ValidOption() =>
        VanillaOption.Create(
            CurrencyPair.Parse("EURUSD"),
            OptionType.Call,
            1.10m,
            Now.AddDays(30),
            new Money(1_000_000m, new Currency("EUR")),
            Direction.Buy,
            Now).Value;
}