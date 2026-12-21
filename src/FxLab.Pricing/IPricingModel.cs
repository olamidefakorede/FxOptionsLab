using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>
/// A way of valuing an option. Models receive input the engine has already validated, so they
/// only do the maths.
/// </summary>
public interface IPricingModel
{
    /// <summary>The name this model is registered under and selected by in configuration.</summary>
    string Name { get; }

    /// <summary>Whether this model can value the given kind of option.</summary>
    bool Supports(IOption option);

    /// <summary>Price and Greeks per 1 unit of base currency, in quote-currency terms.</summary>
    PricingResult Calculate(in PricingInput input);
}