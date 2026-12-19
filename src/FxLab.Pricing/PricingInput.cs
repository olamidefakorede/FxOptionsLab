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
    OptionType Type);