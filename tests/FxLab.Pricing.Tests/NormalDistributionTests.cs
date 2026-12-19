using FsCheck.Xunit;

namespace FxLab.Pricing.Tests;

public class NormalDistributionTests
{
    // Reference values were computed with 60-digit arithmetic and rounded to the nearest double.

    [Theory]
    [InlineData(0.0, 0.5)]
    [InlineData(0.5, 0.6914624612740131)]
    [InlineData(-0.5, 0.3085375387259869)]
    [InlineData(1.0, 0.8413447460685429)]
    [InlineData(-1.0, 0.15865525393145705)]
    [InlineData(1.96, 0.9750021048517795)]
    [InlineData(-1.96, 0.024997895148220435)]
    [InlineData(2.0, 0.9772498680518208)]
    [InlineData(-2.0, 0.02275013194817921)]
    [InlineData(3.0, 0.9986501019683699)]
    [InlineData(-3.0, 0.0013498980316300946)]
    [InlineData(3.5, 0.9997673709209645)]
    [InlineData(-3.5, 0.00023262907903552504)]
    [InlineData(5.0, 0.9999997133484281)]
    [InlineData(8.0, 0.9999999999999993)]
    [InlineData(10.0, 1.0)]
    public void Cdf_MatchesReferenceValues(double x, double expected) =>
        Approx.Equal(expected, NormalDistribution.Cdf(x), absolute: 1e-14);

    [Theory]
    [InlineData(-3.0, 0.0013498980316300946)]
    [InlineData(-5.0, 2.866515718791939e-07)]
    [InlineData(-8.0, 6.220960574271784e-16)]
    [InlineData(-10.0, 7.619853024160525e-24)]
    [InlineData(-20.0, 2.7536241186062337e-89)]
    [InlineData(-37.0, 5.725571222524577e-300)]
    public void Cdf_LowerTail_IsAccurateRelatively(double x, double expected) =>
        Approx.Equal(expected, NormalDistribution.Cdf(x), relative: 1e-11);

    [Theory]
    [InlineData(0.0, 0.3989422804014327)]
    [InlineData(1.0, 0.24197072451914334)]
    [InlineData(-1.0, 0.24197072451914334)]
    [InlineData(2.0, 0.05399096651318805)]
    [InlineData(3.0, 0.0044318484119380075)]
    [InlineData(5.0, 1.4867195147342977e-06)]
    [InlineData(10.0, 7.694598626706419e-23)]
    [InlineData(20.0, 5.520948362159764e-88)]
    public void Pdf_MatchesReferenceValues(double x, double expected) =>
        Approx.Equal(expected, NormalDistribution.Pdf(x), relative: 1e-12);

    [Theory]
    [InlineData(-3.0)]
    [InlineData(-1.0)]
    [InlineData(0.0)]
    [InlineData(0.7)]
    [InlineData(2.0)]
    [InlineData(4.0)]
    public void Pdf_IsTheDerivativeOfCdf(double x)
    {
        // Central difference: (N(x + h) - N(x - h)) / 2h approaches N'(x), which is the density.
        const double h = 1e-5;
        var slope = (NormalDistribution.Cdf(x + h) - NormalDistribution.Cdf(x - h)) / (2 * h);

        Approx.Equal(NormalDistribution.Pdf(x), slope, absolute: 1e-9);
    }

    // ---- special values ----

    [Fact]
    public void Cdf_OfNaN_IsNaN() =>
        Assert.True(double.IsNaN(NormalDistribution.Cdf(double.NaN)));

    [Fact]
    public void Pdf_OfNaN_IsNaN() =>
        Assert.True(double.IsNaN(NormalDistribution.Pdf(double.NaN)));

    [Fact]
    public void Cdf_AtInfinity_IsZeroAndOne()
    {
        Assert.Equal(0.0, NormalDistribution.Cdf(double.NegativeInfinity));
        Assert.Equal(1.0, NormalDistribution.Cdf(double.PositiveInfinity));
    }

    [Fact]
    public void Pdf_AtInfinity_IsZero()
    {
        Assert.Equal(0.0, NormalDistribution.Pdf(double.NegativeInfinity));
        Assert.Equal(0.0, NormalDistribution.Pdf(double.PositiveInfinity));
    }

    [Fact]
    public void Cdf_FarInTheTails_UnderflowsCleanlyToZeroAndOne()
    {
        Assert.Equal(0.0, NormalDistribution.Cdf(-50.0));
        Assert.Equal(1.0, NormalDistribution.Cdf(50.0));
        Assert.Equal(0.0, NormalDistribution.Cdf(-1e300));
        Assert.Equal(1.0, NormalDistribution.Cdf(1e300));
    }

    [Fact]
    public void Cdf_IsContinuousWhereTheSeriesHandsOverToTheContinuedFraction()
    {
        // The series is used for |x| < 2 * sqrt(2) and the continued fraction beyond it.
        // The true difference over a gap of 2 * step is about pdf(x) * 2 * step, roughly 1.5e-14.
        const double handover = 2.8284271247461903;
        const double step = 1e-12;

        var seriesSide = NormalDistribution.Cdf(-handover + step);
        var fractionSide = NormalDistribution.Cdf(-handover - step);

        Approx.Equal(
            NormalDistribution.Pdf(handover) * 2 * step,
            seriesSide - fractionSide,
            absolute: 1e-13);
    }

    // ---- properties: FsCheck feeds random integers, we turn them into x = k / 10 ----

    private static double X(int k) => k / 10.0;

    [Property]
    public bool Cdf_IsSymmetric(int k)
    {
        var x = X(k);
        return Math.Abs(NormalDistribution.Cdf(x) + NormalDistribution.Cdf(-x) - 1.0) <= 1e-15;
    }

    [Property]
    public bool Cdf_NeverDecreases(int a, int b)
    {
        var (low, high) = a <= b ? (X(a), X(b)) : (X(b), X(a));
        return NormalDistribution.Cdf(low) <= NormalDistribution.Cdf(high) + 1e-15;
    }

    [Property]
    public bool Cdf_StaysBetweenZeroAndOne(int k)
    {
        var p = NormalDistribution.Cdf(X(k));
        return p >= 0.0 && p <= 1.0;
    }

    [Property]
    public bool Pdf_IsSymmetricAndNeverNegative(int k)
    {
        var x = X(k);
        return NormalDistribution.Pdf(x) == NormalDistribution.Pdf(-x) && NormalDistribution.Pdf(x) >= 0.0;
    }
}