using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>Builds validated pricing inputs from an option and current market data.</summary>
public interface IPricingEngine
{
    /// <summary>Prices an option using a registered model and the supplied spot.</summary>
    Result<PricingResult> Price(IOption option, double spot, string modelName);
}