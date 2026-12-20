using FxLab.Domain;

using static FxLab.Pricing.Tests.Tolerance;

namespace FxLab.Pricing.Tests;

public class GridRateCurveTests
{
    private static readonly Currency Usd = new("USD");
    private static readonly Currency Gbp = new("GBP");
    private static readonly Currency Eur = new("EUR");

    private static RatePoint Point(int days, double rate) => new(new Tenor(days), rate);

    private static Dictionary<Currency, IReadOnlyList<RatePoint>> Curves() => new()
    {
        [Usd] = new[] { Point(30, 0.050), Point(90, 0.052), Point(365, 0.045) },
        [Gbp] = new[] { Point(30, 0.040), Point(365, 0.046) },
    };

    private static GridRateCurve Curve(OutOfRangePolicy policy = OutOfRangePolicy.Reject) =>
        GridRateCurve.Create(Curves(), policy).Value;

    // ---- Create ----

    [Fact]
    public void Create_WithValidCurves_Succeeds()
    {
        Assert.True(GridRateCurve.Create(Curves(), OutOfRangePolicy.Reject).IsSuccess);
    }

    [Fact]
    public void Create_WithNoCurves_Fails()
    {
        var empty = new Dictionary<Currency, IReadOnlyList<RatePoint>>();

        Assert.Equal("ratecurve.empty", GridRateCurve.Create(empty, OutOfRangePolicy.Reject).Error.Code);
    }

    [Fact]
    public void Create_WithACurveThatHasNoPoints_Fails()
    {
        var curves = new Dictionary<Currency, IReadOnlyList<RatePoint>> { [Usd] = Array.Empty<RatePoint>() };

        Assert.Equal("grid.axis.empty", GridRateCurve.Create(curves, OutOfRangePolicy.Reject).Error.Code);
    }

    [Fact]
    public void Create_WithTenorsOutOfOrder_Fails()
    {
        var curves = new Dictionary<Currency, IReadOnlyList<RatePoint>>
        {
            [Usd] = new[] { Point(90, 0.052), Point(30, 0.050) },
        };

        Assert.Equal("grid.axis.notAscending", GridRateCurve.Create(curves, OutOfRangePolicy.Reject).Error.Code);
    }

    [Fact]
    public void Create_WithANonFiniteRate_Fails()
    {
        var curves = new Dictionary<Currency, IReadOnlyList<RatePoint>>
        {
            [Usd] = new[] { Point(30, 0.050), Point(90, double.NaN) },
        };

        Assert.Equal("ratecurve.rate.notFinite", GridRateCurve.Create(curves, OutOfRangePolicy.Reject).Error.Code);
    }

    [Fact]
    public void Create_WithAnUndefinedPolicy_Fails()
    {
        var result = GridRateCurve.Create(Curves(), (OutOfRangePolicy)99);

        Assert.Equal("ratecurve.policy.undefined", result.Error.Code);
    }

    [Fact]
    public void Create_CopiesItsInputs_SoLaterChangesDoNotMatter()
    {
        var usd = new[] { Point(30, 0.050), Point(90, 0.052) };
        var curves = new Dictionary<Currency, IReadOnlyList<RatePoint>> { [Usd] = usd };
        var curve = GridRateCurve.Create(curves, OutOfRangePolicy.Reject).Value;

        usd[1] = Point(90, 0.900);

        Assert.Equal(0.052, curve.GetRate(Usd, new Tenor(90)).Value);
    }

    // ---- GetRate ----

    [Theory]
    [InlineData(30, 0.050)]
    [InlineData(90, 0.052)]
    [InlineData(365, 0.045)]
    public void GetRate_AtAGridNode_ReturnsTheStoredRateExactly(int days, double expected)
    {
        Assert.Equal(expected, Curve().GetRate(Usd, new Tenor(days)).Value);
    }

    [Theory]
    [InlineData(60, 0.051)]
    [InlineData(200, 0.0492)]
    public void GetRate_BetweenNodes_InterpolatesLinearly(int days, double expected)
    {
        Close(expected, Curve().GetRate(Usd, new Tenor(days)).Value, absolute: 1e-12);
    }

    [Fact]
    public void GetRate_KeepsEachCurrencyIndependent()
    {
        // 170 of the 335 days between 30 and 365: 0.040 + 0.006 * 170 / 335
        Close(0.043044776119403, Curve().GetRate(Gbp, new Tenor(200)).Value, absolute: 1e-12);
    }

    [Fact]
    public void GetRate_ForAnUnknownCurrency_Fails()
    {
        var result = Curve().GetRate(Eur, new Tenor(90));

        Assert.False(result.IsSuccess);
        Assert.Equal("ratecurve.currency.unknown", result.Error.Code);
        Assert.Equal("currency", result.Error.Field);
    }

    [Theory]
    [InlineData(1, 0.050)]
    [InlineData(1000, 0.045)]
    public void GetRate_OutsideTheGrid_WithClamp_ReturnsTheEdgeRate(int days, double expected)
    {
        Assert.Equal(expected, Curve(OutOfRangePolicy.Clamp).GetRate(Usd, new Tenor(days)).Value);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1000)]
    public void GetRate_OutsideTheGrid_WithReject_Fails(int days)
    {
        var result = Curve(OutOfRangePolicy.Reject).GetRate(Usd, new Tenor(days));

        Assert.False(result.IsSuccess);
        Assert.Equal("grid.outOfRange", result.Error.Code);
        Assert.Equal("tenor", result.Error.Field);
    }

    [Fact]
    public void GetRate_AllowsNegativeRates()
    {
        var curves = new Dictionary<Currency, IReadOnlyList<RatePoint>>
        {
            [Usd] = new[] { Point(30, -0.005), Point(90, -0.004) },
        };
        var curve = GridRateCurve.Create(curves, OutOfRangePolicy.Reject).Value;

        Close(-0.0045, curve.GetRate(Usd, new Tenor(60)).Value, absolute: 1e-12);
    }

    [Property]
    public bool GetRate_StaysWithinTheRangeOfTheNodeRates(ushort offset)
    {
        var days = 30 + offset % 336;   // 30 to 365, the whole grid

        var rate = Curve().GetRate(Usd, new Tenor(days)).Value;

        return rate >= 0.045 - 1e-12 && rate <= 0.052 + 1e-12;
    }
}