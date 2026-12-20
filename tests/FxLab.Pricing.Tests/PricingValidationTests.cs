using FxLab.Domain;

namespace FxLab.Pricing.Tests;

public class PricingValidationTests
{
    private static readonly PricingInput Valid =
        new(1.10, 1.15, 0.5, 0.04, 0.02, 0.08, OptionType.Call);

    private static PricingInput WithField(string field, double value) => field switch
    {
        "spot" => Valid with { Spot = value },
        "strike" => Valid with { Strike = value },
        "timeToExpiry" => Valid with { TimeToExpiry = value },
        "vol" => Valid with { Vol = value },
        "domesticRate" => Valid with { DomesticRate = value },
        "foreignRate" => Valid with { ForeignRate = value },
        _ => throw new ArgumentException($"Unknown field '{field}'.", nameof(field)),
    };

    private static PricingInput Map(byte s, byte k, byte t, byte rd, byte rf, byte v, OptionType type) =>
        new(Spot: 0.5 + s / 255.0 * 1.5,
            Strike: 0.5 + k / 255.0 * 1.5,
            TimeToExpiry: 0.01 + t / 255.0 * 3.0,
            DomesticRate: -0.02 + rd / 255.0 * 0.10,
            ForeignRate: -0.02 + rf / 255.0 * 0.10,
            Vol: 0.01 + v / 255.0 * 0.6,
            Type: type);

    // ---- Validate ----

    [Fact]
    public void Validate_AcceptsAValidInput_AndReturnsItUnchanged()
    {
        var result = Valid.Validate();

        Assert.True(result.IsSuccess);
        Assert.Equal(Valid, result.Value);
    }

    [Theory]
    [InlineData("spot", 0.0)]
    [InlineData("spot", -1.0)]
    [InlineData("spot", double.NaN)]
    [InlineData("spot", double.PositiveInfinity)]
    [InlineData("strike", 0.0)]
    [InlineData("strike", -1.0)]
    [InlineData("strike", double.NaN)]
    [InlineData("strike", double.PositiveInfinity)]
    [InlineData("timeToExpiry", -0.5)]
    [InlineData("timeToExpiry", double.NaN)]
    [InlineData("timeToExpiry", double.PositiveInfinity)]
    [InlineData("vol", 0.0)]
    [InlineData("vol", -0.1)]
    [InlineData("vol", double.NaN)]
    [InlineData("vol", double.PositiveInfinity)]
    [InlineData("domesticRate", double.NaN)]
    [InlineData("domesticRate", double.PositiveInfinity)]
    [InlineData("domesticRate", double.NegativeInfinity)]
    [InlineData("foreignRate", double.NaN)]
    [InlineData("foreignRate", double.PositiveInfinity)]
    [InlineData("foreignRate", double.NegativeInfinity)]
    public void Validate_RejectsBadValues_WithStableCodeAndFieldName(string field, double value)
    {
        var result = WithField(field, value).Validate();

        Assert.False(result.IsSuccess);
        Assert.Equal($"pricing.{field}.invalid", result.Error.Code);
        Assert.Equal(field, result.Error.Field);
    }

    [Fact]
    public void Validate_RejectsAnUndefinedOptionType()
    {
        var result = (Valid with { Type = (OptionType)99 }).Validate();

        Assert.False(result.IsSuccess);
        Assert.Equal("pricing.type.undefined", result.Error.Code);
        Assert.Equal("type", result.Error.Field);
    }

    [Fact]
    public void Validate_AllowsZeroTimeToExpiry()
    {
        Assert.True((Valid with { TimeToExpiry = 0.0 }).Validate().IsSuccess);
    }

    [Fact]
    public void Validate_AllowsNegativeRates()
    {
        var input = Valid with { DomesticRate = -0.01, ForeignRate = -0.02 };

        Assert.True(input.Validate().IsSuccess);
    }

    [Fact]
    public void Validate_ReportsTheFirstProblemInFieldOrder()
    {
        var result = (Valid with { Spot = -1.0, Vol = 0.0 }).Validate();

        Assert.Equal("pricing.spot.invalid", result.Error.Code);
    }

    // ---- TryPrice and TryCalculate ----

    [Fact]
    public void TryPrice_ForAValidInput_EqualsPrice()
    {
        var result = GarmanKohlhagen.TryPrice(Valid);

        Assert.True(result.IsSuccess);
        Assert.Equal(GarmanKohlhagen.Price(Valid), result.Value);
    }

    [Fact]
    public void TryCalculate_ForAValidInput_EqualsCalculate()
    {
        var result = GarmanKohlhagen.TryCalculate(Valid);

        Assert.True(result.IsSuccess);
        Assert.Equal(GarmanKohlhagen.Calculate(Valid), result.Value);
    }

    [Fact]
    public void TryPrice_ForAnInvalidInput_ReturnsTheValidationError_NotNaN()
    {
        var result = GarmanKohlhagen.TryPrice(Valid with { Vol = 0.0 });

        Assert.False(result.IsSuccess);
        Assert.Equal("pricing.vol.invalid", result.Error.Code);
    }

    [Fact]
    public void TryCalculate_ForAnInvalidInput_ReturnsTheValidationError()
    {
        var result = GarmanKohlhagen.TryCalculate(Valid with { Spot = -1.0 });

        Assert.False(result.IsSuccess);
        Assert.Equal("pricing.spot.invalid", result.Error.Code);
    }

    // A finite, individually plausible number can still overflow: exp(1000) is infinity.
    private static readonly PricingInput Overflowing =
        new(1.0, 1.0, 1.0, -1000.0, 0.0, 0.10, OptionType.Call);

    [Fact]
    public void TryPrice_WhenTheMathOverflows_FailsWithNonFiniteResult()
    {
        var result = GarmanKohlhagen.TryPrice(Overflowing);

        Assert.False(result.IsSuccess);
        Assert.Equal("pricing.result.nonFinite", result.Error.Code);
    }

    [Fact]
    public void TryCalculate_WhenTheMathOverflows_FailsWithNonFiniteResult()
    {
        var result = GarmanKohlhagen.TryCalculate(Overflowing);

        Assert.False(result.IsSuccess);
        Assert.Equal("pricing.result.nonFinite", result.Error.Code);
    }

    // ---- Properties ----

    private static bool NoNonFiniteSuccess(PricingInput input)
    {
        var price = GarmanKohlhagen.TryPrice(input);
        var greeks = GarmanKohlhagen.TryCalculate(input);

        var priceOk = !price.IsSuccess || double.IsFinite(price.Value);
        var greeksOk = !greeks.IsSuccess
            || (double.IsFinite(greeks.Value.Price) && double.IsFinite(greeks.Value.Delta)
                && double.IsFinite(greeks.Value.Gamma) && double.IsFinite(greeks.Value.Vega)
                && double.IsFinite(greeks.Value.Theta));

        return priceOk && greeksOk;
    }

    // FsCheck's double generator includes NaN and the infinities.
    [Property]
    public bool ArbitraryDoubles_NeverProduceANonFiniteSuccess(
        double spot, double strike, double time, double vol, double rd, double rf, bool isCall) =>
        NoNonFiniteSuccess(new PricingInput(
            spot, strike, time, rd, rf, vol, isCall ? OptionType.Call : OptionType.Put));

    // Finite but extreme values, from tiny to astronomically large, to provoke overflow.
    [Property]
    public bool ExtremeFiniteInputs_NeverProduceANonFiniteSuccess(
        byte s, byte k, byte t, byte rd, byte rf, byte v, bool isCall) =>
        NoNonFiniteSuccess(new PricingInput(
            Spot: Math.Pow(10.0, s / 255.0 * 16.0 - 8.0),
            Strike: Math.Pow(10.0, k / 255.0 * 16.0 - 8.0),
            TimeToExpiry: Math.Pow(10.0, t / 255.0 * 6.0 - 3.0),
            DomesticRate: (rd / 255.0 - 0.5) * 400.0,
            ForeignRate: (rf / 255.0 - 0.5) * 400.0,
            Vol: Math.Pow(10.0, v / 255.0 * 4.0 - 3.0),
            Type: isCall ? OptionType.Call : OptionType.Put));

    [Property]
    public bool SensibleInputs_AlwaysSucceed(byte s, byte k, byte t, byte rd, byte rf, byte v)
    {
        var call = Map(s, k, t, rd, rf, v, OptionType.Call);
        var put = call with { Type = OptionType.Put };

        return GarmanKohlhagen.TryPrice(call).IsSuccess && GarmanKohlhagen.TryPrice(put).IsSuccess
            && GarmanKohlhagen.TryCalculate(call).IsSuccess && GarmanKohlhagen.TryCalculate(put).IsSuccess;
    }
}