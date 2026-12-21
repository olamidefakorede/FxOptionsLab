using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>The Garman-Kohlhagen closed-form model, for European vanilla options.</summary>
public sealed class GarmanKohlhagenModel : IPricingModel
{
    public const string ModelName = "GarmanKohlhagen";

    public string Name => ModelName;

    public bool Supports(IOption option)
    {
        ArgumentNullException.ThrowIfNull(option);

        return option is VanillaOption;
    }

    public PricingResult Calculate(in PricingInput input) => GarmanKohlhagen.Calculate(input);
}