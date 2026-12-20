namespace FxLab.Pricing;

/// <summary>What a grid lookup does when the query falls outside the grid (FR-6 AC2).</summary>
public enum OutOfRangePolicy
{
    /// <summary>Use the value at the nearest edge of the grid.</summary>
    Clamp,

    /// <summary>Fail with a <c>grid.outOfRange</c> error.</summary>
    Reject,
}