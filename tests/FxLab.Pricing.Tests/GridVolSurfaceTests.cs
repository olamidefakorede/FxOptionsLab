using FxLab.Domain;

using static FxLab.Pricing.Tests.Tolerance;

namespace FxLab.Pricing.Tests;

public class GridVolSurfaceTests
{
    private static readonly CurrencyPair EurUsd = CurrencyPair.Parse("EURUSD");
    private static readonly CurrencyPair GbpUsd = CurrencyPair.Parse("GBPUSD");
    private static readonly CurrencyPair UsdJpy = CurrencyPair.Parse("USDJPY");

    // Tenors 30 and 90 days, strikes 1.00 and 1.20. Rows are tenors, columns are strikes.
    private static VolGrid EurUsdGrid() => new(
        new[] { new Tenor(30), new Tenor(90) },
        new[] { 1.00, 1.20 },
        new[] { new[] { 0.08, 0.10 }, new[] { 0.09, 0.12 } });

    private static Dictionary<CurrencyPair, VolGrid> Grids() => new()
    {
        [EurUsd] = EurUsdGrid(),
        [GbpUsd] = new VolGrid(
            new[] { new Tenor(30), new Tenor(90) },
            new[] { 1.20, 1.40 },
            new[] { new[] { 0.07, 0.09 }, new[] { 0.08, 0.10 } }),
    };

    private static GridVolSurface Surface(OutOfRangePolicy policy = OutOfRangePolicy.Reject) =>
        GridVolSurface.Create(Grids(), policy).Value;

    private static Result<GridVolSurface> CreateWith(VolGrid grid) =>
        GridVolSurface.Create(new Dictionary<CurrencyPair, VolGrid> { [EurUsd] = grid }, OutOfRangePolicy.Reject);

    // ---- Create ----

    [Fact]
    public void Create_WithValidGrids_Succeeds()
    {
        Assert.True(GridVolSurface.Create(Grids(), OutOfRangePolicy.Reject).IsSuccess);
    }

    [Fact]
    public void Create_WithAnUndefinedPolicy_Fails()
    {
        Assert.Equal("volsurface.policy.undefined", GridVolSurface.Create(Grids(), (OutOfRangePolicy)99).Error.Code);
    }

    [Fact]
    public void Create_WithNoSurfaces_Fails()
    {
        var empty = new Dictionary<CurrencyPair, VolGrid>();

        Assert.Equal("volsurface.empty", GridVolSurface.Create(empty, OutOfRangePolicy.Reject).Error.Code);
    }

    [Fact]
    public void Create_WithTenorsOutOfOrder_Fails()
    {
        var grid = new VolGrid(
            new[] { new Tenor(90), new Tenor(30) },
            new[] { 1.00, 1.20 },
            new[] { new[] { 0.08, 0.10 }, new[] { 0.09, 0.12 } });

        Assert.Equal("grid.axis.notAscending", CreateWith(grid).Error.Code);
    }

    [Fact]
    public void Create_WithNoStrikes_Fails()
    {
        var grid = new VolGrid(
            new[] { new Tenor(30) },
            Array.Empty<double>(),
            new[] { Array.Empty<double>() });

        Assert.Equal("grid.axis.empty", CreateWith(grid).Error.Code);
    }

    [Fact]
    public void Create_WithTheWrongNumberOfRows_Fails()
    {
        var grid = new VolGrid(
            new[] { new Tenor(30), new Tenor(90) },
            new[] { 1.00, 1.20 },
            new[] { new[] { 0.08, 0.10 } });

        var result = CreateWith(grid);

        Assert.Equal("volsurface.shape.mismatch", result.Error.Code);
        Assert.Equal("vols", result.Error.Field);
    }

    [Fact]
    public void Create_WithARowOfTheWrongLength_Fails()
    {
        var grid = new VolGrid(
            new[] { new Tenor(30), new Tenor(90) },
            new[] { 1.00, 1.20 },
            new[] { new[] { 0.08, 0.10 }, new[] { 0.09 } });

        Assert.Equal("volsurface.shape.mismatch", CreateWith(grid).Error.Code);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.1)]
    [InlineData(double.NaN)]
    public void Create_WithABadVol_Fails(double bad)
    {
        var grid = new VolGrid(
            new[] { new Tenor(30), new Tenor(90) },
            new[] { 1.00, 1.20 },
            new[] { new[] { 0.08, bad }, new[] { 0.09, 0.12 } });

        Assert.Equal("volsurface.vol.invalid", CreateWith(grid).Error.Code);
    }

    [Fact]
    public void Create_CopiesItsInputs_SoLaterChangesDoNotMatter()
    {
        var row = new[] { 0.08, 0.10 };
        var grid = new VolGrid(new[] { new Tenor(30) }, new[] { 1.00, 1.20 }, new[] { row });
        var surface = CreateWith(grid).Value;

        row[0] = 9.9;

        Assert.Equal(0.08, surface.GetVol(EurUsd, new Tenor(30), 1.00).Value);
    }

    // ---- GetVol ----

    [Theory]
    [InlineData(30, 1.00, 0.08)]
    [InlineData(30, 1.20, 0.10)]
    [InlineData(90, 1.00, 0.09)]
    [InlineData(90, 1.20, 0.12)]
    public void GetVol_AtAGridNode_ReturnsTheStoredVolExactly(int days, double strike, double expected)
    {
        Assert.Equal(expected, Surface().GetVol(EurUsd, new Tenor(days), strike).Value);
    }

    [Theory]
    [InlineData(60, 1.00, 0.085)]       // halfway along tenor, on a strike node
    [InlineData(30, 1.10, 0.09)]        // halfway along strike, on a tenor node
    [InlineData(60, 1.10, 0.0975)]      // the centre of the cell
    [InlineData(45, 1.05, 0.088125)]    // a quarter of the way along both axes
    public void GetVol_InsideACell_InterpolatesBilinearly(int days, double strike, double expected)
    {
        Close(expected, Surface().GetVol(EurUsd, new Tenor(days), strike).Value, absolute: 1e-12);
    }

    [Fact]
    public void GetVol_KeepsEachPairIndependent()
    {
        Assert.Equal(0.07, Surface().GetVol(GbpUsd, new Tenor(30), 1.20).Value);
        Assert.Equal(0.08, Surface().GetVol(EurUsd, new Tenor(30), 1.00).Value);
    }

    [Fact]
    public void GetVol_ForAnUnknownPair_Fails()
    {
        var result = Surface().GetVol(UsdJpy, new Tenor(30), 150.0);

        Assert.False(result.IsSuccess);
        Assert.Equal("volsurface.pair.unknown", result.Error.Code);
        Assert.Equal("pair", result.Error.Field);
    }

    [Theory]
    [InlineData(1, 1.00, 0.08)]
    [InlineData(1000, 1.00, 0.09)]
    [InlineData(30, 0.5, 0.08)]
    [InlineData(30, 5.0, 0.10)]
    [InlineData(1000, 5.0, 0.12)]
    public void GetVol_OutsideTheGrid_WithClamp_UsesTheNearestEdge(int days, double strike, double expected)
    {
        Assert.Equal(expected, Surface(OutOfRangePolicy.Clamp).GetVol(EurUsd, new Tenor(days), strike).Value);
    }

    [Theory]
    [InlineData(1, 1.10, "tenor")]
    [InlineData(1000, 1.10, "tenor")]
    [InlineData(60, 0.5, "strike")]
    [InlineData(60, 5.0, "strike")]
    [InlineData(1, 5.0, "tenor")]       // both are out: the tenor is checked first
    public void GetVol_OutsideTheGrid_WithReject_FailsNamingTheAxis(int days, double strike, string field)
    {
        var result = Surface(OutOfRangePolicy.Reject).GetVol(EurUsd, new Tenor(days), strike);

        Assert.False(result.IsSuccess);
        Assert.Equal("grid.outOfRange", result.Error.Code);
        Assert.Equal(field, result.Error.Field);
    }

    [Fact]
    public void GetVol_WithANonFiniteStrike_Fails()
    {
        var result = Surface(OutOfRangePolicy.Clamp).GetVol(EurUsd, new Tenor(60), double.NaN);

        Assert.Equal("grid.query.notFinite", result.Error.Code);
        Assert.Equal("strike", result.Error.Field);
    }

    [Property]
    public bool GetVol_StaysWithinTheRangeOfTheNodeVols(byte t, byte k)
    {
        var days = 30 + t % 61;                  // 30 to 90
        var strike = 1.0 + k / 255.0 * 0.2;      // about 1.00 to 1.20; clamping covers rounding at the edge

        var vol = Surface(OutOfRangePolicy.Clamp).GetVol(EurUsd, new Tenor(days), strike).Value;

        return vol >= 0.08 - 1e-12 && vol <= 0.12 + 1e-12;
    }
}