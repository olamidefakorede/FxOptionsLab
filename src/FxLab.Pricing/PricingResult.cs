namespace FxLab.Pricing;

/// <summary>
/// Price and Greeks from one model run. Delta is spot delta (per 1 unit of spot), gamma is per
/// unit of spot squared, vega is per 1.00 of vol, and theta is per year (the change in value as
/// time passes, so usually negative for a long option).
/// </summary>
public readonly record struct PricingResult(
    double Price,
    double Delta,
    double Gamma,
    double Vega,
    double Theta);