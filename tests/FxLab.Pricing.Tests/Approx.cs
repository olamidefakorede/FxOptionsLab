namespace FxLab.Pricing.Tests;

internal static class Approx
{
    /// <summary>Passes when |expected - actual| is at most absolute + relative * |expected|.</summary>
    public static void Equal(double expected, double actual, double absolute = 0.0, double relative = 0.0)
    {
        var allowed = absolute + relative * Math.Abs(expected);
        var difference = Math.Abs(expected - actual);

        Assert.True(
            difference <= allowed,
            $"Expected {expected:R} but got {actual:R} (difference {difference:E2}, allowed {allowed:E2}).");
    }
}