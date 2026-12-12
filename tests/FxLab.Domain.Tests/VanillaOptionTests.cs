namespace FxLab.Domain.Tests;

public class VanillaOptionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);
    private static readonly CurrencyPair EurUsd = CurrencyPair.Parse("EURUSD");

    // Builds a valid option unless a test overrides one argument by name.
    private static Result<VanillaOption> Create(
        CurrencyPair? pair = null,
        OptionType type = OptionType.Call,
        decimal strike = 1.10m,
        DateTimeOffset? expiry = null,
        Money? notional = null,
        Direction direction = Direction.Buy)
        => VanillaOption.Create(
            pair ?? EurUsd,
            type,
            strike,
            expiry ?? Now.AddDays(30),
            notional ?? new Money(1_000_000m, new Currency("EUR")),
            direction,
            Now);

    private static void AssertFails(Result<VanillaOption> result, string code, string field)
    {
        Assert.True(result.IsFailure);
        Assert.Equal(code, result.Error.Code);
        Assert.Equal(field, result.Error.Field);
    }

    [Fact]
    public void Create_WithValidInputs_Succeeds()
    {
        var result = Create();

        Assert.True(result.IsSuccess);
        var option = result.Value;
        Assert.Equal(EurUsd, option.Pair);
        Assert.Equal(OptionType.Call, option.Type);
        Assert.Equal(1.10m, option.Strike);
        Assert.Equal(Now.AddDays(30), option.Expiry);
        Assert.Equal(new Money(1_000_000m, new Currency("EUR")), option.Notional);
        Assert.Equal(Direction.Buy, option.Direction);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.0001)]
    public void Create_WithNonPositiveStrike_Fails(double strike)
    {
        AssertFails(Create(strike: (decimal)strike), "option.strike.invalid", "strike");
    }

    [Fact]
    public void Create_WithExpiryInThePast_Fails()
    {
        AssertFails(Create(expiry: Now.AddDays(-1)), "option.expiry.invalid", "expiry");
    }

    [Fact]
    public void Create_WithExpiryExactlyNow_Fails()
    {
        AssertFails(Create(expiry: Now), "option.expiry.invalid", "expiry");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_WithNonPositiveNotional_Fails(int amount)
    {
        var notional = new Money(amount, new Currency("EUR"));

        AssertFails(Create(notional: notional), "option.notional.invalid", "notional");
    }

    [Fact]
    public void Create_WithNotionalNotInBaseCurrency_Fails()
    {
        var notional = new Money(1_000_000m, new Currency("USD"));

        AssertFails(Create(notional: notional), "option.notional.currency", "notional");
    }

    [Fact]
    public void Create_WithUndefinedOptionType_Fails()
    {
        AssertFails(Create(type: (OptionType)99), "option.type.invalid", "type");
    }

    [Fact]
    public void Create_WithUndefinedDirection_Fails()
    {
        AssertFails(Create(direction: (Direction)99), "option.direction.invalid", "direction");
    }

    [Fact]
    public void Create_WithDefaultPair_Fails()
    {
        AssertFails(Create(pair: default(CurrencyPair)), "option.pair.invalid", "pair");
    }

    [Fact]
    public void Create_SameInputs_ProducesEqualOptions()
    {
        Assert.Equal(Create().Value, Create().Value);
    }

    [Fact]
    public void Create_PutSell_IsExposedThroughIOption()
    {
        IOption option = Create(type: OptionType.Put, direction: Direction.Sell).Value;

        Assert.Equal(OptionType.Put, option.Type);
        Assert.Equal(Direction.Sell, option.Direction);
    }
}