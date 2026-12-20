namespace FxLab.Pricing;

/// <summary>
/// Where a query falls on a <see cref="GridAxis"/>: between nodes <see cref="Lower"/> and
/// <see cref="Upper"/>, <see cref="Weight"/> of the way along. At an exact node, or when clamped
/// to an edge, <c>Lower == Upper</c> and <c>Weight == 0</c>.
/// </summary>
public readonly record struct Bracket(int Lower, int Upper, double Weight)
{
    /// <summary>The linearly interpolated value from one value per node.</summary>
    public double Apply(ReadOnlySpan<double> values) =>
        values[Lower] * (1.0 - Weight) + values[Upper] * Weight;
}