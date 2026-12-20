using FxLab.Domain;

using Microsoft.Extensions.Configuration;

using static FxLab.Pricing.Tests.Tolerance;

namespace FxLab.Pricing.Tests;

public class VolSurfaceOptionsTests
{
    private static readonly CurrencyPair EurUsd = CurrencyPair.Parse("EURUSD");

    private static VolGridOptions Grid() => new()
    {
        TenorDays = new List<int> { 30, 90 },
        Strikes = new List<double> { 1.00, 1.20 },
        Vols = new List<List<double>>
        {
            new List<double> { 0.08, 0.10 },
            new List<double> { 0.09, 0.12 },
        },
    };

    private static VolSurfaceOptions EurUsdOptions() => new()
    {
        Policy = OutOfRangePolicy.Reject,
        Surfaces = { ["EURUSD"] = Grid() },
    };

    [Fact]
    public void ToSurface_BuildsAWorkingSurface()
    {
        var surface = EurUsdOptions().ToSurface().Value;

        Close(0.0975, surface.GetVol(EurUsd, new Tenor(60), 1.10).Value, absolute: 1e-12);
    }

    [Fact]
    public void ToSurface_WithAnInvalidPairKey_Fails()
    {
        var options = new VolSurfaceOptions { Surfaces = { ["EURUS"] = Grid() } };

        Assert.Equal("volsurface.pair.invalid", options.ToSurface().Error.Code);
    }

    [Fact]
    public void ToSurface_WithTheSamePairTwice_Fails()
    {
        var options = EurUsdOptions();
        options.Surfaces["eurusd"] = Grid();

        Assert.Equal("volsurface.pair.duplicate", options.ToSurface().Error.Code);
    }

    [Fact]
    public void ToSurface_WithATenorOfZeroDays_Fails()
    {
        var options = EurUsdOptions();
        options.Surfaces["EURUSD"].TenorDays[0] = 0;

        var result = options.ToSurface();

        Assert.Equal("volsurface.tenor.invalid", result.Error.Code);
        Assert.Equal("tenorDays", result.Error.Field);
    }

    [Fact]
    public void ToSurface_PassesGridProblemsThrough()
    {
        var options = EurUsdOptions();
        options.Surfaces["EURUSD"].Vols[0][0] = 0.0;

        Assert.Equal("volsurface.vol.invalid", options.ToSurface().Error.Code);
    }

    [Fact]
    public void ToSurface_WithNoSurfaces_Fails()
    {
        Assert.Equal("volsurface.empty", new VolSurfaceOptions().ToSurface().Error.Code);
    }

    [Fact]
    public void Options_DefaultToRejectingOutOfRangeQueries()
    {
        Assert.Equal(OutOfRangePolicy.Reject, new VolSurfaceOptions().Policy);
    }

    [Fact]
    public void BindingFromConfiguration_BuildsTheSameSurface()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Policy"] = "Reject",
                ["Surfaces:EURUSD:TenorDays:0"] = "30",
                ["Surfaces:EURUSD:TenorDays:1"] = "90",
                ["Surfaces:EURUSD:Strikes:0"] = "1.00",
                ["Surfaces:EURUSD:Strikes:1"] = "1.20",
                ["Surfaces:EURUSD:Vols:0:0"] = "0.08",
                ["Surfaces:EURUSD:Vols:0:1"] = "0.10",
                ["Surfaces:EURUSD:Vols:1:0"] = "0.09",
                ["Surfaces:EURUSD:Vols:1:1"] = "0.12",
            })
            .Build();

        var surface = config.Get<VolSurfaceOptions>()!.ToSurface().Value;

        Close(0.0975, surface.GetVol(EurUsd, new Tenor(60), 1.10).Value, absolute: 1e-12);
    }
}