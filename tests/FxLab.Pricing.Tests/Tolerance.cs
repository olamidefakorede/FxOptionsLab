namespace FxLab.Pricing.Tests;

internal static class Tolerance
{
    /// <summary>Passes when |expected - actual| is within absolute + relative * |expected|. NaN fails.</summary>
    public static void Close(double expected, double actual, double absolute, double relative = 0)
    {
        var tolerance = absolute + relative * Math.Abs(expected);
        Assert.InRange(actual, expected - tolerance, expected + tolerance);
    }
}