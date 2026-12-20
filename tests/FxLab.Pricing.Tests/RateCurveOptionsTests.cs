using FxLab.Domain;

using Microsoft.Extensions.Configuration;

using static FxLab.Pricing.Tests.Tolerance;

namespace FxLab.Pricing.Tests;

public class RateCurveOptionsTests
{
    private static readonly Currency Usd = new("USD");

    private static RatePointOptions Point(int days, double rate) => new() { TenorDays = days, Rate = rate };

    private static RateCurveOptions UsdOptions() => new()
    {
        Policy = OutOfRangePolicy.Reject,
        Curves = new Dictionary<string, List<RatePointOptions>>
        {
            ["USD"] = new List<RatePointOptions> { Point(30, 0.050), Point(90, 0.052) },
        },
    };

    [Fact]
    public void ToCurve_BuildsAWorkingCurve()
    {
        var curve = UsdOptions().ToCurve().Value;

        Close(0.051, curve.GetRate(Usd, new Tenor(60)).Value, absolute: 1e-12);
    }

    [Fact]
    public void ToCurve_WithAnUnsupportedCurrencyKey_Fails()
    {
        var options = UsdOptions();
        options.Curves["XXX"] = new List<RatePointOptions> { Point(30, 0.01) };

        Assert.Equal("ratecurve.currency.invalid", options.ToCurve().Error.Code);
    }

    [Fact]
    public void ToCurve_WithTheSameCurrencyTwice_Fails()
    {
        var options = UsdOptions();
        options.Curves["usd"] = new List<RatePointOptions> { Point(30, 0.01) };

        Assert.Equal("ratecurve.currency.duplicate", options.ToCurve().Error.Code);
    }

    [Fact]
    public void ToCurve_WithATenorOfZeroDays_Fails()
    {
        var options = UsdOptions();
        options.Curves["USD"][0].TenorDays = 0;

        var result = options.ToCurve();

        Assert.Equal("ratecurve.tenor.invalid", result.Error.Code);
        Assert.Equal("tenorDays", result.Error.Field);
    }

    [Fact]
    public void ToCurve_PassesGridProblemsThrough()
    {
        var options = UsdOptions();
        options.Curves["USD"] = new List<RatePointOptions> { Point(90, 0.052), Point(30, 0.050) };

        Assert.Equal("grid.axis.notAscending", options.ToCurve().Error.Code);
    }

    [Fact]
    public void Options_DefaultToRejectingOutOfRangeQueries()
    {
        Assert.Equal(OutOfRangePolicy.Reject, new RateCurveOptions().Policy);
    }

    [Fact]
    public void ToCurve_WithNoCurves_Fails()
    {
        Assert.Equal("ratecurve.empty", new RateCurveOptions().ToCurve().Error.Code);
    }

    [Fact]
    public void BindingFromConfiguration_BuildsTheSameCurve()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Policy"] = "Clamp",
                ["Curves:USD:0:TenorDays"] = "30",
                ["Curves:USD:0:Rate"] = "0.05",
                ["Curves:USD:1:TenorDays"] = "90",
                ["Curves:USD:1:Rate"] = "0.052",
            })
            .Build();

        var curve = config.Get<RateCurveOptions>()!.ToCurve().Value;

        Close(0.051, curve.GetRate(Usd, new Tenor(60)).Value, absolute: 1e-12);
        Assert.Equal(0.052, curve.GetRate(Usd, new Tenor(1000)).Value);   // Clamp took effect
    }

    [Fact]
    public void BindingFromConfiguration_WithoutAPolicy_KeepsTheRejectDefault()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Curves:USD:0:TenorDays"] = "30",
                ["Curves:USD:0:Rate"] = "0.05",
                ["Curves:USD:1:TenorDays"] = "90",
                ["Curves:USD:1:Rate"] = "0.052",
            })
            .Build();

        var curve = config.Get<RateCurveOptions>()!.ToCurve().Value;

        Assert.Equal("grid.outOfRange", curve.GetRate(Usd, new Tenor(1000)).Error.Code);
    }
}