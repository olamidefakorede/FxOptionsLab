using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>An <see cref="IRateCurve"/> backed by one grid of (tenor, rate) points per currency.</summary>
public sealed class GridRateCurve : IRateCurve
{
    private readonly Dictionary<Currency, Curve> _curves;
    private readonly OutOfRangePolicy _policy;

    private GridRateCurve(Dictionary<Currency, Curve> curves, OutOfRangePolicy policy)
    {
        _curves = curves;
        _policy = policy;
    }

    public static Result<GridRateCurve> Create(
        IReadOnlyDictionary<Currency, IReadOnlyList<RatePoint>> curves,
        OutOfRangePolicy policy)
    {
        ArgumentNullException.ThrowIfNull(curves);

        if (!Enum.IsDefined(policy))
        {
            return Fail("ratecurve.policy.undefined", "The out-of-range policy is not defined.", "policy");
        }

        if (curves.Count == 0)
        {
            return Fail("ratecurve.empty", "At least one currency curve is required.", "curves");
        }

        var built = new Dictionary<Currency, Curve>();
        foreach (var (currency, points) in curves)
        {
            var axis = GridAxis.Create(points.Select(p => (double)p.Tenor.Days).ToArray(), "tenor");
            if (!axis.IsSuccess)
            {
                return Result<GridRateCurve>.Failure(axis.Error);
            }

            var rates = points.Select(p => p.Rate).ToArray();
            if (rates.Any(rate => !double.IsFinite(rate)))
            {
                return Fail("ratecurve.rate.notFinite", $"Rates for {currency} must be finite numbers.", "rate");
            }

            built[currency] = new Curve(axis.Value, rates);
        }

        return Result<GridRateCurve>.Success(new GridRateCurve(built, policy));
    }

    public Result<double> GetRate(Currency currency, Tenor tenor)
    {
        if (!_curves.TryGetValue(currency, out var curve))
        {
            return Result<double>.Failure(
                new Error("ratecurve.currency.unknown", $"No rate curve for {currency}.", "currency"));
        }

        return curve.Axis.Locate(tenor.Days, _policy, "tenor")
            .Map(bracket => bracket.Apply(curve.Rates));
    }

    private static Result<GridRateCurve> Fail(string code, string message, string field) =>
        Result<GridRateCurve>.Failure(new Error(code, message, field));

    private readonly record struct Curve(GridAxis Axis, double[] Rates);
}