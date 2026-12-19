using FsCheck.Xunit;

using FxLab.Domain;

namespace FxLab.Pricing.Tests;

public class GarmanKohlhagenTests
{
    // Passes when |expected - actual| <= absolute + relative * |expected|. NaN always fails.
    private static void Close(double expected, double actual, double absolute, double relative = 0)
    {
        var tolerance = absolute + relative * Math.Abs(expected);
        Assert.InRange(actual, expected - tolerance, expected + tolerance);
    }

    // Reference values: 50-digit arithmetic, cross-checked by numerical integration of the payoff.
    [Theory]
    [InlineData(1.10, 1.10, 1.0, 0.05, 0.03, 0.10, OptionType.Call, 0.053555770633715265)]
    [InlineData(1.10, 1.10, 1.0, 0.05, 0.03, 0.10, OptionType.Put, 0.032418050681141674)]
    [InlineData(1.10, 1.15, 0.5, 0.04, 0.02, 0.08, OptionType.Call, 0.010415273191030708)]
    [InlineData(1.10, 1.15, 0.5, 0.04, 0.02, 0.08, OptionType.Put, 0.048588930369714271)]
    [InlineData(1.20, 1.10, 0.25, 0.045, 0.025, 0.09, OptionType.Call, 0.10521468442210726)]
    [InlineData(1.20, 1.10, 0.25, 0.045, 0.025, 0.09, OptionType.Put, 0.00038564474639007622)]
    [InlineData(1.10, 1.30, 7.0 / 365.0, 0.04, 0.02, 0.07, OptionType.Call, 9.9831156148506584e-70)]
    [InlineData(1.10, 1.30, 7.0 / 365.0, 0.04, 0.02, 0.07, OptionType.Put, 0.19942495904184468)]
    [InlineData(150.0, 145.0, 0.75, 0.005, 0.045, 0.11, OptionType.Call, 5.7856186400465145)]
    [InlineData(150.0, 145.0, 0.75, 0.005, 0.045, 0.11, OptionType.Put, 5.2209102398448968)]
    [InlineData(1.05, 1.00, 2.0, -0.005, 0.01, 0.12, OptionType.Call, 0.078949361665955729)]
    [InlineData(1.05, 1.00, 2.0, -0.005, 0.01, 0.12, OptionType.Put, 0.059790921778030677)]
    [InlineData(1.00, 1.20, 2.0, 0.03, 0.01, 0.50, OptionType.Call, 0.22224154360990373)]
    [InlineData(1.00, 1.20, 2.0, 0.03, 0.01, 0.50, OptionType.Put, 0.37216031060424684)]
    [InlineData(1.00, 1.00, 1.0, 0.0, 0.0, 0.20, OptionType.Call, 0.079655674554057967)]
    [InlineData(1.00, 1.00, 1.0, 0.0, 0.0, 0.20, OptionType.Put, 0.079655674554057967)]
    public void Price_MatchesHighPrecisionReference(
        double spot, double strike, double time, double rd, double rf, double vol,
        OptionType type, double expected)
    {
        var input = new PricingInput(spot, strike, time, rd, rf, vol, type);

        Close(expected, GarmanKohlhagen.Price(input), absolute: 1e-12, relative: 1e-10);
    }

    [Theory]
    [InlineData(1.20, 1.10, 0.10, OptionType.Call, 0.10)]
    [InlineData(1.00, 1.10, 0.10, OptionType.Call, 0.0)]
    [InlineData(1.00, 1.10, 0.00, OptionType.Put, 0.10)]
    [InlineData(1.20, 1.10, 0.00, OptionType.Put, 0.0)]
    [InlineData(1.10, 1.10, 0.00, OptionType.Call, 0.0)]
    [InlineData(1.10, 1.10, 0.20, OptionType.Put, 0.0)]
    public void Price_AtExpiry_IsIntrinsicValue(
        double spot, double strike, double vol, OptionType type, double expected)
    {
        var input = new PricingInput(spot, strike, 0.0, 0.05, 0.03, vol, type);

        Close(expected, GarmanKohlhagen.Price(input), absolute: 1e-12);
    }

    [Theory]
    [InlineData(1.20, 1.10, OptionType.Call, 0.10)]
    [InlineData(1.00, 1.10, OptionType.Put, 0.10)]
    public void Price_JustBeforeExpiry_ApproachesIntrinsicValue(
        double spot, double strike, OptionType type, double intrinsic)
    {
        var input = new PricingInput(spot, strike, 1e-9, 0.05, 0.03, 0.10, type);

        Close(intrinsic, GarmanKohlhagen.Price(input), absolute: 1e-9);
    }

    [Fact]
    public void Price_WhenRatesAreEqualAndAtTheMoney_CallEqualsPut()
    {
        var call = new PricingInput(1.0, 1.0, 1.0, 0.03, 0.03, 0.20, OptionType.Call);
        var put = call with { Type = OptionType.Put };

        Close(GarmanKohlhagen.Price(call), GarmanKohlhagen.Price(put), absolute: 1e-12);
    }

    [Fact]
    public void Price_WithUndefinedOptionType_ThrowsBecauseItIsABug()
    {
        var input = new PricingInput(1.1, 1.1, 1.0, 0.05, 0.03, 0.10, (OptionType)99);

        Assert.Throws<ArgumentOutOfRangeException>(() => GarmanKohlhagen.Price(input));
    }

    // ---- Properties: rules that hold for any input. Bytes are mapped onto sensible ranges. ----

    private static PricingInput Map(byte s, byte k, byte t, byte rd, byte rf, byte v, OptionType type) =>
        new(Spot: 0.5 + s / 255.0 * 1.5,
            Strike: 0.5 + k / 255.0 * 1.5,
            TimeToExpiry: 0.01 + t / 255.0 * 3.0,
            DomesticRate: -0.02 + rd / 255.0 * 0.10,
            ForeignRate: -0.02 + rf / 255.0 * 0.10,
            Vol: 0.01 + v / 255.0 * 0.6,
            Type: type);

    [Property]
    public bool PutCallParity_Holds(byte s, byte k, byte t, byte rd, byte rf, byte v)
    {
        var call = Map(s, k, t, rd, rf, v, OptionType.Call);
        var put = call with { Type = OptionType.Put };
        var forward = call.Spot * Math.Exp(-call.ForeignRate * call.TimeToExpiry)
                      - call.Strike * Math.Exp(-call.DomesticRate * call.TimeToExpiry);

        var difference = GarmanKohlhagen.Price(call) - GarmanKohlhagen.Price(put);

        return Math.Abs(difference - forward) <= 1e-12;
    }

    [Property]
    public bool Price_StaysWithinNoArbitrageBounds(byte s, byte k, byte t, byte rd, byte rf, byte v)
    {
        var callInput = Map(s, k, t, rd, rf, v, OptionType.Call);
        var putInput = callInput with { Type = OptionType.Put };
        var foreign = callInput.Spot * Math.Exp(-callInput.ForeignRate * callInput.TimeToExpiry);
        var domestic = callInput.Strike * Math.Exp(-callInput.DomesticRate * callInput.TimeToExpiry);
        const double eps = 1e-12;

        var call = GarmanKohlhagen.Price(callInput);
        var put = GarmanKohlhagen.Price(putInput);

        return call >= Math.Max(foreign - domestic, 0.0) - eps && call <= foreign + eps
            && put >= Math.Max(domestic - foreign, 0.0) - eps && put <= domestic + eps;
    }

    [Property]
    public bool Price_NeverFallsAsVolatilityRises(byte s, byte k, byte t, byte rd, byte rf, byte v)
    {
        var call = Map(s, k, t, rd, rf, v, OptionType.Call);
        var put = call with { Type = OptionType.Put };

        static bool Rises(PricingInput input) =>
            GarmanKohlhagen.Price(input with { Vol = input.Vol + 0.01 })
            >= GarmanKohlhagen.Price(input) - 1e-12;

        return Rises(call) && Rises(put);
    }

    [Property]
    public bool Price_MovesTheRightWayAsStrikeRises(byte s, byte k, byte t, byte rd, byte rf, byte v)
    {
        var call = Map(s, k, t, rd, rf, v, OptionType.Call);
        var put = call with { Type = OptionType.Put };

        var callHigherStrike = GarmanKohlhagen.Price(call with { Strike = call.Strike + 0.01 });
        var putHigherStrike = GarmanKohlhagen.Price(put with { Strike = put.Strike + 0.01 });

        return callHigherStrike <= GarmanKohlhagen.Price(call) + 1e-12
            && putHigherStrike >= GarmanKohlhagen.Price(put) - 1e-12;
    }
}