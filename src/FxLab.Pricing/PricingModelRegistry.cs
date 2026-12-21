using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>The registered pricing models, looked up by name without regard to case.</summary>
public sealed class PricingModelRegistry : Registry<string, IPricingModel>
{
    public PricingModelRegistry()
        : base("pricing.model", "model", StringComparer.OrdinalIgnoreCase)
    {
    }

    /// <summary>Registers a model under its own <see cref="IPricingModel.Name"/>.</summary>
    public Result<Unit> Register(IPricingModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        if (string.IsNullOrWhiteSpace(model.Name))
        {
            return Result<Unit>.Failure(
                new Error("pricing.model.name.invalid", "A pricing model needs a name.", "name"));
        }

        return Register(model.Name, model);
    }
}