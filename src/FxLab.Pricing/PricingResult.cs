namespace FxLab.Pricing;

/// <summary>Price and Greeks from one model run. Task 2.3 fills only <see cref="Price"/>.</summary>
public readonly record struct PricingResult(
    double Price,
    double Delta,
    double Gamma,
    double Vega,
    double Theta);