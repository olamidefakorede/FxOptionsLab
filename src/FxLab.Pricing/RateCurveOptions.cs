using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>
/// Configuration for <see cref="GridRateCurve"/>. Plain settable properties so the configuration
/// binder can fill it in; <see cref="ToCurve"/> validates it and builds the immutable curve.
/// Keys of <see cref="Curves"/> are currency codes such as "USD".
/// </summary>
public sealed class RateCurveOptions
{
    public OutOfRangePolicy Policy { get; set; } = OutOfRangePolicy.Reject;

    public Dictionary<string, List<RatePointOptions>> Curves { get; set; } = new();

    public Result<GridRateCurve> ToCurve()
    {
        var curves = new Dictionary<Currency, IReadOnlyList<RatePoint>>();

        foreach (var (key, points) in Curves)
        {
            if (!Currency.TryParse(key, out var currency))
            {
                return Fail("ratecurve.currency.invalid", $"'{key}' is not a supported currency.", "curves");
            }

            if (curves.ContainsKey(currency))
            {
                return Fail("ratecurve.currency.duplicate", $"The currency {currency.Code} appears more than once.", "curves");
            }

            if (points.Any(point => point.TenorDays <= 0))
            {
                return Fail("ratecurve.tenor.invalid", $"Tenors for {currency.Code} must be at least 1 day.", "tenorDays");
            }

            curves[currency] = points
                .Select(point => new RatePoint(new Tenor(point.TenorDays), point.Rate))
                .ToList();
        }

        return GridRateCurve.Create(curves, Policy);
    }

    private static Result<GridRateCurve> Fail(string code, string message, string field) =>
        Result<GridRateCurve>.Failure(new Error(code, message, field));
}

/// <summary>One configured rate point: a tenor in days and a continuously compounded zero rate.</summary>
public sealed class RatePointOptions
{
    public int TenorDays { get; set; }

    public double Rate { get; set; }
}