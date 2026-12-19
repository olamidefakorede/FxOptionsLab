using FsCheck.Xunit;

using FxLab.Domain;

namespace FxLab.Pricing.Tests;

public class GreeksTests
{
    // Same helpers as GarmanKohlhagenTests; we'll share them when a third file needs them.
    private static void Close(double expected, double actual, double absolute, double relative = 0)
    {
        var tolerance = absolute + relative * Math.Abs(expected);
        Assert.InRange(actual, expected - tolerance, expected + tolerance);
    }

    private static PricingInput Map(byte s, byte k, byte t, byte rd, byte rf, byte v, OptionType type) =>
        new(Spot: 0.5 + s / 255.0 * 1.5,
            Strike: 0.5 + k / 255.0 * 1.5,
            TimeToExpiry: 0.01 + t / 255.0 * 3.0,
            DomesticRate: -0.02 + rd / 255.0 * 0.10,
            ForeignRate: -0.02 + rf / 255.0 * 0.10,
            Vol: 0.01 + v / 255.0 * 0.6,
            Type: type);

    // Reference values: 50-digit analytic formulas, confirmed by numerical differentiation of the price.
    [Theory]
    [InlineData(1.10, 1.10, 1.0, 0.05, 0.03, 0.10, OptionType.Call,
        0.58101187966623183, 3.4112758810630711, 0.4127643816086317, -0.030742691901402926)]
    [InlineData(1.10, 1.10, 1.0, 0.05, 0.03, 0.10, OptionType.Put,
        -0.38943365388227635, 3.4112758810630711, 0.4127643816086317, -0.01044977616096442)]
    [InlineData(1.10, 1.15, 0.5, 0.04, 0.02, 0.08, OptionType.Call,
        0.2779138912286262, 5.3624584532455297, 0.25954298913708368, -0.026460933810355244)]
    [InlineData(1.10, 1.15, 0.5, 0.04, 0.02, 0.08, OptionType.Put,
        -0.71213594252054186, 5.3624584532455297, 0.25954298913708368, -0.0031528911807262019)]
    [InlineData(1.20, 1.10, 0.25, 0.045, 0.025, 0.09, OptionType.Call,
        0.97453231463991731, 0.86669377094058288, 0.028080878178474882, -0.023708672824488663)]
    [InlineData(1.20, 1.10, 0.25, 0.045, 0.025, 0.09, OptionType.Put,
        -0.019237175983477423, 0.86669377094058288, 0.028080878178474882, -0.0045755118349344671)]
    [InlineData(150.0, 145.0, 0.75, 0.005, 0.045, 0.11, OptionType.Call,
        0.51753021855244315, 0.026886480234748426, 49.908028935751766, -0.52581271744023819)]
    [InlineData(150.0, 145.0, 0.75, 0.005, 0.045, 0.11, OptionType.Put,
        -0.44928295916909967, 0.026886480234748426, 49.908028935751766, -6.3295153257705029)]
    [InlineData(1.05, 1.00, 2.0, -0.005, 0.01, 0.12, OptionType.Call,
        0.56609272158482614, 2.1529445736661655, 0.56966913419206743, -0.0085688604691307886)]
    [InlineData(1.05, 1.00, 2.0, -0.005, 0.01, 0.12, OptionType.Put,
        -0.41410595172192917, 2.1529445736661655, 0.56966913419206743, -0.02391119737427256)]
    public void Calculate_MatchesHighPrecisionReference(
        double spot, double strike, double time, double rd, double rf, double vol, OptionType type,
        double delta, double gamma, double vega, double theta)
    {
        var result = GarmanKohlhagen.Calculate(new PricingInput(spot, strike, time, rd, rf, vol, type));

        Close(delta, result.Delta, absolute: 1e-12, relative: 1e-10);
        Close(gamma, result.Gamma, absolute: 1e-12, relative: 1e-10);
        Close(vega, result.Vega, absolute: 1e-12, relative: 1e-10);
        Close(theta, result.Theta, absolute: 1e-12, relative: 1e-10);
    }

    private static double CentralDifference(Func<double, double> f, double x, double step) =>
        (f(x + step) - f(x - step)) / (2.0 * step);

    private static double SecondDifference(Func<double, double> f, double x, double step) =>
        (f(x + step) - 2.0 * f(x) + f(x - step)) / (step * step);

    private static double PriceOf(PricingInput input) => GarmanKohlhagen.Price(input);

    // FR-5 AC1: analytic Greeks agree with bumped re-pricing. Step sizes were tuned so that
    // truncation and rounding errors both stay far below the tolerances.
    [Theory]
    [InlineData(1.10, 1.10, 1.0, 0.05, 0.03, 0.10, OptionType.Call)]
    [InlineData(1.10, 1.10, 1.0, 0.05, 0.03, 0.10, OptionType.Put)]
    [InlineData(1.10, 1.15, 0.5, 0.04, 0.02, 0.08, OptionType.Call)]
    [InlineData(1.10, 1.15, 0.5, 0.04, 0.02, 0.08, OptionType.Put)]
    [InlineData(1.20, 1.10, 0.25, 0.045, 0.025, 0.09, OptionType.Call)]
    [InlineData(1.20, 1.10, 0.25, 0.045, 0.025, 0.09, OptionType.Put)]
    [InlineData(150.0, 145.0, 0.75, 0.005, 0.045, 0.11, OptionType.Call)]
    [InlineData(150.0, 145.0, 0.75, 0.005, 0.045, 0.11, OptionType.Put)]
    [InlineData(1.05, 1.00, 2.0, -0.005, 0.01, 0.12, OptionType.Call)]
    [InlineData(1.05, 1.00, 2.0, -0.005, 0.01, 0.12, OptionType.Put)]
    public void Calculate_AgreesWithFiniteDifferences(
        double spot, double strike, double time, double rd, double rf, double vol, OptionType type)
    {
        var input = new PricingInput(spot, strike, time, rd, rf, vol, type);
        var greeks = GarmanKohlhagen.Calculate(input);

        var delta = CentralDifference(s => PriceOf(input with { Spot = s }), input.Spot, 1e-5 * input.Spot);
        var gamma = SecondDifference(s => PriceOf(input with { Spot = s }), input.Spot, 5e-5 * input.Spot);
        var vega = CentralDifference(v => PriceOf(input with { Vol = v }), input.Vol, 1e-5);
        var theta = -CentralDifference(t => PriceOf(input with { TimeToExpiry = t }), input.TimeToExpiry, 1e-5);

        Close(greeks.Delta, delta, absolute: 1e-7, relative: 1e-7);
        Close(greeks.Gamma, gamma, absolute: 1e-5, relative: 1e-5);
        Close(greeks.Vega, vega, absolute: 1e-7, relative: 1e-7);
        Close(greeks.Theta, theta, absolute: 1e-7, relative: 1e-7);
    }

    [Theory]
    [InlineData(1.20, 1.10, 0.10, OptionType.Call, 1.0)]
    [InlineData(1.00, 1.10, 0.10, OptionType.Call, 0.0)]
    [InlineData(1.10, 1.10, 0.10, OptionType.Call, 0.0)]
    [InlineData(1.00, 1.10, 0.00, OptionType.Put, -1.0)]
    [InlineData(1.20, 1.10, 0.00, OptionType.Put, 0.0)]
    [InlineData(1.10, 1.10, 0.20, OptionType.Put, 0.0)]
    public void Calculate_AtExpiry_GivesStepDeltaAndNoOtherGreeks(
        double spot, double strike, double vol, OptionType type, double expectedDelta)
    {
        var sign = type == OptionType.Call ? 1.0 : -1.0;
        var result = GarmanKohlhagen.Calculate(new PricingInput(spot, strike, 0.0, 0.05, 0.03, vol, type));

        Close(Math.Max(sign * (spot - strike), 0.0), result.Price, absolute: 1e-12);
        Assert.Equal(expectedDelta, result.Delta);
        Assert.Equal(0.0, result.Gamma);
        Assert.Equal(0.0, result.Vega);
        Assert.Equal(0.0, result.Theta);
    }

    [Fact]
    public void Calculate_WithUndefinedOptionType_ThrowsBecauseItIsABug()
    {
        var input = new PricingInput(1.1, 1.1, 1.0, 0.05, 0.03, 0.10, (OptionType)99);

        Assert.Throws<ArgumentOutOfRangeException>(() => GarmanKohlhagen.Calculate(input));
    }

    // ---- Properties ----

    [Property]
    public bool Delta_StaysWithinItsBounds(byte s, byte k, byte t, byte rd, byte rf, byte v)
    {
        var call = Map(s, k, t, rd, rf, v, OptionType.Call);
        var put = call with { Type = OptionType.Put };
        var discount = Math.Exp(-call.ForeignRate * call.TimeToExpiry);
        const double eps = 1e-12;

        var callDelta = GarmanKohlhagen.Calculate(call).Delta;
        var putDelta = GarmanKohlhagen.Calculate(put).Delta;

        // True bound is e^(-rf*T). It is at most 1 only when the foreign rate is not negative.
        var withinDiscount = callDelta >= -eps && callDelta <= discount + eps
                             && putDelta <= eps && putDelta >= -discount - eps;
        var withinOne = call.ForeignRate < 0.0 || (callDelta <= 1.0 + eps && putDelta >= -1.0 - eps);

        return withinDiscount && withinOne;
    }

    [Property]
    public bool CallAndPut_DifferOnlyByTheForeignDiscount_InDelta_AndShareGammaAndVega(
        byte s, byte k, byte t, byte rd, byte rf, byte v)
    {
        var callInput = Map(s, k, t, rd, rf, v, OptionType.Call);
        var discount = Math.Exp(-callInput.ForeignRate * callInput.TimeToExpiry);

        var call = GarmanKohlhagen.Calculate(callInput);
        var put = GarmanKohlhagen.Calculate(callInput with { Type = OptionType.Put });

        return Math.Abs(call.Delta - put.Delta - discount) <= 1e-12
            && Math.Abs(call.Gamma - put.Gamma) <= 1e-12
            && Math.Abs(call.Vega - put.Vega) <= 1e-12;
    }

    [Property]
    public bool Greeks_AreFinite_AndGammaAndVegaAreNeverNegative(
        byte s, byte k, byte t, byte rd, byte rf, byte v)
    {
        var callInput = Map(s, k, t, rd, rf, v, OptionType.Call);

        static bool Sound(PricingResult r) =>
            double.IsFinite(r.Price) && double.IsFinite(r.Delta) && double.IsFinite(r.Gamma)
            && double.IsFinite(r.Vega) && double.IsFinite(r.Theta)
            && r.Gamma >= 0.0 && r.Vega >= 0.0;

        return Sound(GarmanKohlhagen.Calculate(callInput))
            && Sound(GarmanKohlhagen.Calculate(callInput with { Type = OptionType.Put }));
    }

    [Property]
    public bool Calculate_PriceMatchesPrice(byte s, byte k, byte t, byte rd, byte rf, byte v)
    {
        var call = Map(s, k, t, rd, rf, v, OptionType.Call);
        var put = call with { Type = OptionType.Put };

        return Math.Abs(GarmanKohlhagen.Calculate(call).Price - GarmanKohlhagen.Price(call)) <= 1e-14
            && Math.Abs(GarmanKohlhagen.Calculate(put).Price - GarmanKohlhagen.Price(put)) <= 1e-14;
    }
}