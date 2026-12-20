using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>An <see cref="IVolSurface"/> backed by one rectangular grid per currency pair.</summary>
public sealed class GridVolSurface : IVolSurface
{
    private readonly Dictionary<CurrencyPair, Surface> _surfaces;
    private readonly OutOfRangePolicy _policy;

    private GridVolSurface(Dictionary<CurrencyPair, Surface> surfaces, OutOfRangePolicy policy)
    {
        _surfaces = surfaces;
        _policy = policy;
    }

    public static Result<GridVolSurface> Create(
        IReadOnlyDictionary<CurrencyPair, VolGrid> grids,
        OutOfRangePolicy policy)
    {
        ArgumentNullException.ThrowIfNull(grids);

        if (!Enum.IsDefined(policy))
        {
            return Fail("volsurface.policy.undefined", "The out-of-range policy is not defined.", "policy");
        }

        if (grids.Count == 0)
        {
            return Fail("volsurface.empty", "At least one pair surface is required.", "surfaces");
        }

        var built = new Dictionary<CurrencyPair, Surface>();
        foreach (var (pair, grid) in grids)
        {
            var tenorAxis = GridAxis.Create(grid.Tenors.Select(t => (double)t.Days).ToArray(), "tenor");
            if (!tenorAxis.IsSuccess)
            {
                return Result<GridVolSurface>.Failure(tenorAxis.Error);
            }

            var strikeAxis = GridAxis.Create(grid.Strikes, "strike");
            if (!strikeAxis.IsSuccess)
            {
                return Result<GridVolSurface>.Failure(strikeAxis.Error);
            }

            if (grid.Vols.Count != tenorAxis.Value.Count
                || grid.Vols.Any(row => row.Count != strikeAxis.Value.Count))
            {
                return Fail(
                    "volsurface.shape.mismatch",
                    $"The vols for {pair} need one row per tenor and one column per strike.",
                    "vols");
            }

            var rows = grid.Vols.Select(row => row.ToArray()).ToArray();
            if (rows.Any(row => row.Any(vol => !double.IsFinite(vol) || vol <= 0.0)))
            {
                return Fail(
                    "volsurface.vol.invalid",
                    $"Every vol for {pair} must be a finite number above zero.",
                    "vols");
            }

            built[pair] = new Surface(tenorAxis.Value, strikeAxis.Value, rows);
        }

        return Result<GridVolSurface>.Success(new GridVolSurface(built, policy));
    }

    public Result<double> GetVol(CurrencyPair pair, Tenor tenor, double strike)
    {
        if (!_surfaces.TryGetValue(pair, out var surface))
        {
            return Result<double>.Failure(
                new Error("volsurface.pair.unknown", $"No vol surface for {pair}.", "pair"));
        }

        return surface.TenorAxis.Locate(tenor.Days, _policy, "tenor")
            .Bind(tenorBracket => surface.StrikeAxis.Locate(strike, _policy, "strike")
                .Map(strikeBracket => Blend(surface.Rows, tenorBracket, strikeBracket)));
    }

    // Interpolate along strike inside each of the two neighbouring tenor rows, then along tenor.
    private static double Blend(double[][] rows, Bracket tenor, Bracket strike)
    {
        var lower = strike.Apply(rows[tenor.Lower]);
        var upper = strike.Apply(rows[tenor.Upper]);

        return lower * (1.0 - tenor.Weight) + upper * tenor.Weight;
    }

    private static Result<GridVolSurface> Fail(string code, string message, string field) =>
        Result<GridVolSurface>.Failure(new Error(code, message, field));

    private readonly record struct Surface(GridAxis TenorAxis, GridAxis StrikeAxis, double[][] Rows);
}