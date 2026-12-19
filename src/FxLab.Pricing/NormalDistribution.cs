namespace FxLab.Pricing;

/// <summary>The standard normal distribution: cumulative distribution N(x) and density phi(x).</summary>
public static class NormalDistribution
{
    private const double Sqrt2 = 1.4142135623730951;
    private const double SqrtPi = 1.772453850905516;
    private const double InvSqrt2Pi = 0.3989422804014327;   // 1 / sqrt(2 * pi)

    // erf(z) comes from a power series below this z, and erfc(z) from a continued fraction at or above it.
    private const double SeriesLimit = 2.0;
    private const int ContinuedFractionDepth = 60;

    /// <summary>Probability that a standard normal variable is at most <paramref name="x"/>.</summary>
    public static double Cdf(double x)
    {
        if (double.IsNaN(x))
        {
            return double.NaN;
        }

        var z = Math.Abs(x) / Sqrt2;

        // The probability of landing beyond -|x| on the low side: the smaller of the two tails,
        // so computing it never subtracts two nearly equal numbers.
        var lowerTail = z < SeriesLimit
            ? 0.5 - 0.5 * Erf(z)
            : 0.5 * Erfc(z);

        return x < 0.0 ? lowerTail : 1.0 - lowerTail;
    }

    /// <summary>Height of the standard normal bell curve at <paramref name="x"/>.</summary>
    public static double Pdf(double x) => InvSqrt2Pi * Math.Exp(-0.5 * x * x);

    // erf(z) = 2/sqrt(pi) * exp(-z^2) * sum over n of 2^n * z^(2n+1) / (1 * 3 * 5 * ... * (2n+1)).
    // Every term is positive, so there is no cancellation. Each term is the previous one
    // times 2z^2 / (2n+1). Used for 0 <= z < SeriesLimit, where it needs at most about 31 terms.
    private static double Erf(double z)
    {
        var term = z;
        var total = z;
        var twoZSquared = 2.0 * z * z;

        var n = 0;
        while (term > 1e-17 * total)
        {
            n++;
            term *= twoZSquared / (2 * n + 1);
            total += term;
        }

        return (2.0 / SqrtPi) * Math.Exp(-z * z) * total;
    }

    // erfc(z) = exp(-z^2) / sqrt(pi) / (z + (1/2) / (z + (2/2) / (z + (3/2) / (z + ...)))).
    // Evaluated from the innermost level outwards with a fixed depth. Used for z >= SeriesLimit,
    // where it converges quickly and keeps full relative accuracy in the far tail.
    private static double Erfc(double z)
    {
        var t = z;
        for (var k = ContinuedFractionDepth; k >= 1; k--)
        {
            t = z + (0.5 * k) / t;
        }

        return Math.Exp(-z * z) / (SqrtPi * t);
    }
}