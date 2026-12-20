using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>
/// Configuration for <see cref="GridVolSurface"/>. Keys of <see cref="Surfaces"/> are pairs such
/// as "EURUSD"; one <see cref="Policy"/> applies to both the tenor and strike axes.
/// </summary>
public sealed class VolSurfaceOptions
{
    public OutOfRangePolicy Policy { get; set; } = OutOfRangePolicy.Reject;

    public Dictionary<string, VolGridOptions> Surfaces { get; set; } = new();

    public Result<GridVolSurface> ToSurface()
    {
        var grids = new Dictionary<CurrencyPair, VolGrid>();

        foreach (var (key, surface) in Surfaces)
        {
            if (!CurrencyPair.TryParse(key, out var pair))
            {
                return Fail("volsurface.pair.invalid", $"'{key}' is not a valid currency pair.", "surfaces");
            }

            if (grids.ContainsKey(pair))
            {
                return Fail("volsurface.pair.duplicate", $"The pair {pair} appears more than once.", "surfaces");
            }

            if (surface.TenorDays.Any(days => days <= 0))
            {
                return Fail("volsurface.tenor.invalid", $"Tenors for {pair} must be at least 1 day.", "tenorDays");
            }

            grids[pair] = new VolGrid(
                surface.TenorDays.Select(days => new Tenor(days)).ToList(),
                surface.Strikes,
                surface.Vols);
        }

        return GridVolSurface.Create(grids, Policy);
    }

    private static Result<GridVolSurface> Fail(string code, string message, string field) =>
        Result<GridVolSurface>.Failure(new Error(code, message, field));
}

/// <summary>One configured pair surface; <c>Vols[i][j]</c> is the vol at <c>TenorDays[i]</c> and <c>Strikes[j]</c>.</summary>
public sealed class VolGridOptions
{
    public List<int> TenorDays { get; set; } = new();

    public List<double> Strikes { get; set; } = new();

    public List<List<double>> Vols { get; set; } = new();
}