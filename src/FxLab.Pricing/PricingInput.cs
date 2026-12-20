using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>
/// Everything the Garman-Kohlhagen model needs. Rates are continuously compounded,
/// time is in years (ACT/365) and vol is a decimal (0.10 = 10%).
/// </summary>
public readonly record struct PricingInput(
    double Spot,
    double Strike,
    double TimeToExpiry,
    double DomesticRate,
    double ForeignRate,
    double Vol,
    OptionType Type)
{
    /// <summary>
    /// Checks every field and reports the first problem, in field order. Spot, strike and vol
    /// must be finite and above zero, time must be finite and not negative, rates must be finite.
    /// </summary>
    public Result<PricingInput> Validate()
    {
        if (Type is not (OptionType.Call or OptionType.Put))
        {
            return Result<PricingInput>.Failure(
                new Error("pricing.type.undefined", "Option type is not defined.", "type"));
        }

        if (!double.IsFinite(Spot) || Spot <= 0.0)
        {
            return Fail("spot", "Spot must be a finite number above zero.");
        }

        if (!double.IsFinite(Strike) || Strike <= 0.0)
        {
            return Fail("strike", "Strike must be a finite number above zero.");
        }

        if (!double.IsFinite(TimeToExpiry) || TimeToExpiry < 0.0)
        {
            return Fail("timeToExpiry", "Time to expiry must be a finite number, zero or more.");
        }

        if (!double.IsFinite(Vol) || Vol <= 0.0)
        {
            return Fail("vol", "Volatility must be a finite number above zero.");
        }

        if (!double.IsFinite(DomesticRate))
        {
            return Fail("domesticRate", "Domestic rate must be a finite number.");
        }

        if (!double.IsFinite(ForeignRate))
        {
            return Fail("foreignRate", "Foreign rate must be a finite number.");
        }

        return Result<PricingInput>.Success(this);
    }

    private static Result<PricingInput> Fail(string field, string message) =>
        Result<PricingInput>.Failure(new Error($"pricing.{field}.invalid", message, field));
}