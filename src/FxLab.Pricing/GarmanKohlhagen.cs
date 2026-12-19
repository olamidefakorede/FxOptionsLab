using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>Garman-Kohlhagen (Black-Scholes for FX) price and Greeks of a European option.</summary>
public static class GarmanKohlhagen
{
    /// <summary>
    /// Price per 1 unit of base currency, in quote-currency terms. Exactly at expiry
    /// (<c>TimeToExpiry == 0</c>) it is the intrinsic value. Other invalid inputs
    /// (non-positive vol, spot or strike, negative time) are rejected by the validation
    /// added in task 2.6; until then they produce NaN.
    /// </summary>
    public static double Price(in PricingInput input)
    {
        // +1 for a call, -1 for a put. The put formula is the call formula with the sign
        // of d1 and d2 flipped inside N(), and the whole result negated.
        var sign = Sign(input.Type);

        if (input.TimeToExpiry == 0.0)
        {
            return Math.Max(sign * (input.Spot - input.Strike), 0.0);
        }

        var volSqrtT = input.Vol * Math.Sqrt(input.TimeToExpiry);
        var d1 = (Math.Log(input.Spot / input.Strike)
                  + (input.DomesticRate - input.ForeignRate + 0.5 * input.Vol * input.Vol) * input.TimeToExpiry)
                 / volSqrtT;
        var d2 = d1 - volSqrtT;

        var foreignLeg = input.Spot * Math.Exp(-input.ForeignRate * input.TimeToExpiry);
        var domesticLeg = input.Strike * Math.Exp(-input.DomesticRate * input.TimeToExpiry);

        return sign * (foreignLeg * NormalDistribution.Cdf(sign * d1)
                       - domesticLeg * NormalDistribution.Cdf(sign * d2));
    }

    /// <summary>
    /// Price and Greeks in one pass, sharing d1, d2 and the discount factors.
    /// At <c>TimeToExpiry == 0</c> delta is the step function (an exactly at-the-money option
    /// counts as out of the money) and gamma, vega and theta are zero.
    /// </summary>
    public static PricingResult Calculate(in PricingInput input)
    {
        var sign = Sign(input.Type);

        if (input.TimeToExpiry == 0.0)
        {
            var moneyness = sign * (input.Spot - input.Strike);
            return new PricingResult(
                Price: Math.Max(moneyness, 0.0),
                Delta: moneyness > 0.0 ? sign : 0.0,
                Gamma: 0.0,
                Vega: 0.0,
                Theta: 0.0);
        }

        var sqrtT = Math.Sqrt(input.TimeToExpiry);
        var volSqrtT = input.Vol * sqrtT;
        var d1 = (Math.Log(input.Spot / input.Strike)
                  + (input.DomesticRate - input.ForeignRate + 0.5 * input.Vol * input.Vol) * input.TimeToExpiry)
                 / volSqrtT;
        var d2 = d1 - volSqrtT;

        var foreignDiscount = Math.Exp(-input.ForeignRate * input.TimeToExpiry);
        var domesticDiscount = Math.Exp(-input.DomesticRate * input.TimeToExpiry);
        var foreignLeg = input.Spot * foreignDiscount;
        var domesticLeg = input.Strike * domesticDiscount;

        var n1 = NormalDistribution.Cdf(sign * d1);
        var n2 = NormalDistribution.Cdf(sign * d2);
        var density = NormalDistribution.Pdf(d1);

        var price = sign * (foreignLeg * n1 - domesticLeg * n2);
        var delta = sign * foreignDiscount * n1;
        var gamma = foreignDiscount * density / (input.Spot * volSqrtT);
        var vega = foreignLeg * density * sqrtT;
        var theta = -foreignLeg * density * input.Vol / (2.0 * sqrtT)
                    + sign * (input.ForeignRate * foreignLeg * n1 - input.DomesticRate * domesticLeg * n2);

        return new PricingResult(price, delta, gamma, vega, theta);
    }

    private static double Sign(OptionType type) => type switch
    {
        OptionType.Call => 1.0,
        OptionType.Put => -1.0,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Undefined option type."),
    };
}