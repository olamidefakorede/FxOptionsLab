using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>Coordinates model selection, market-data lookup, and time-to-expiry calculation.</summary>
public sealed class PricingEngine : IPricingEngine
{
    private const double DaysPerYear = 365.0;

    private readonly PricingModelRegistry _models;
    private readonly IVolSurface _volSurface;
    private readonly IRateCurve _rateCurve;
    private readonly TimeProvider _timeProvider;

    public PricingEngine(
        PricingModelRegistry models,
        IVolSurface volSurface,
        IRateCurve rateCurve,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(models);
        ArgumentNullException.ThrowIfNull(volSurface);
        ArgumentNullException.ThrowIfNull(rateCurve);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _models = models;
        _volSurface = volSurface;
        _rateCurve = rateCurve;
        _timeProvider = timeProvider;
    }

    public Result<PricingResult> Price(IOption option, double spot, string modelName)
    {
        ArgumentNullException.ThrowIfNull(option);

        if (string.IsNullOrWhiteSpace(modelName))
        {
            return Fail("pricing.model.name.invalid", "A model name is required.", "model");
        }

        var modelResult = _models.Resolve(modelName);
        if (modelResult.IsFailure)
        {
            return Result<PricingResult>.Failure(modelResult.Error);
        }

        var model = modelResult.Value;
        if (!model.Supports(option))
        {
            return Fail(
                "pricing.model.unsupported",
                $"Model '{model.Name}' does not support this option.",
                "model");
        }

        var remaining = option.Expiry - _timeProvider.GetUtcNow();
        if (remaining < TimeSpan.Zero)
        {
            return Fail("pricing.option.expired", "Cannot price an option after its expiry.", "expiry");
        }

        var tenorDays = Math.Ceiling(remaining.TotalDays);
        if (tenorDays > int.MaxValue)
        {
            return Fail("pricing.option.tenor.invalid", "Time to expiry is too large.", "expiry");
        }

        var tenor = new Tenor(Math.Max(1, (int)tenorDays));
        var timeToExpiry = remaining.TotalDays / DaysPerYear;

        var volResult = _volSurface.GetVol(option.Pair, tenor, (double)option.Strike);
        if (volResult.IsFailure)
        {
            return Result<PricingResult>.Failure(volResult.Error);
        }

        var domesticRateResult = _rateCurve.GetRate(option.Pair.Quote, tenor);
        if (domesticRateResult.IsFailure)
        {
            return Result<PricingResult>.Failure(domesticRateResult.Error);
        }

        var foreignRateResult = _rateCurve.GetRate(option.Pair.Base, tenor);
        if (foreignRateResult.IsFailure)
        {
            return Result<PricingResult>.Failure(foreignRateResult.Error);
        }

        var input = new PricingInput(
            spot,
            (double)option.Strike,
            timeToExpiry,
            domesticRateResult.Value,
            foreignRateResult.Value,
            volResult.Value,
            option.Type);

        var validation = input.Validate();
        if (validation.IsFailure)
        {
            return Result<PricingResult>.Failure(validation.Error);
        }

        var result = model.Calculate(validation.Value);
        return IsFinite(result)
            ? Result<PricingResult>.Success(result)
            : Fail("pricing.result.nonFinite", "The model produced a non-finite value.");
    }

    private static bool IsFinite(PricingResult result) =>
        double.IsFinite(result.Price)
        && double.IsFinite(result.Delta)
        && double.IsFinite(result.Gamma)
        && double.IsFinite(result.Vega)
        && double.IsFinite(result.Theta);

    private static Result<PricingResult> Fail(string code, string message, string? field = null) =>
        Result<PricingResult>.Failure(new Error(code, message, field));
}