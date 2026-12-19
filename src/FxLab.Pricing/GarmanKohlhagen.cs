using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>Garman-Kohlhagen (Black-Scholes for FX) price of a European option.</summary>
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
        if (input.Type is not (OptionType.Call or OptionType.Put))
        {
            throw new ArgumentOutOfRangeException(nameof(input), input.Type, "Undefined option type.");
        }

        // +1 for a call, -1 for a put. The put formula is the call formula with the sign
        // of d1 and d2 flipped inside N(), and the whole result negated.
        var sign = input.Type == OptionType.Call ? 1.0 : -1.0;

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
}