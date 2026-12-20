using FxLab.Domain;

namespace FxLab.Pricing;

/// <summary>A sorted, finite, strictly ascending set of points that queries are located on.</summary>
public sealed class GridAxis
{
    private readonly double[] _points;

    private GridAxis(double[] points) => _points = points;

    public int Count => _points.Length;

    public double Min => _points[0];

    public double Max => _points[^1];

    /// <summary>Builds an axis, copying the points. <paramref name="field"/> names the axis in errors.</summary>
    public static Result<GridAxis> Create(IReadOnlyList<double> points, string field)
    {
        ArgumentNullException.ThrowIfNull(points);

        if (points.Count == 0)
        {
            return Fail("grid.axis.empty", $"The {field} axis needs at least one point.", field);
        }

        for (var i = 0; i < points.Count; i++)
        {
            if (!double.IsFinite(points[i]))
            {
                return Fail("grid.axis.notFinite", $"The {field} axis has a point that is not a finite number.", field);
            }

            if (i > 0 && points[i] <= points[i - 1])
            {
                return Fail("grid.axis.notAscending", $"The {field} axis must be strictly ascending.", field);
            }
        }

        return Result<GridAxis>.Success(new GridAxis(points.ToArray()));
    }

    /// <summary>
    /// Finds where <paramref name="x"/> falls. The edges of the grid are inside it. Outside the
    /// grid the policy decides between the nearest edge and a <c>grid.outOfRange</c> failure.
    /// </summary>
    public Result<Bracket> Locate(double x, OutOfRangePolicy policy, string field)
    {
        if (!double.IsFinite(x))
        {
            return Result<Bracket>.Failure(
                new Error("grid.query.notFinite", $"The {field} value is not a finite number.", field));
        }

        var last = _points.Length - 1;

        if (x < _points[0] || x > _points[last])
        {
            if (policy == OutOfRangePolicy.Reject)
            {
                return Result<Bracket>.Failure(
                    new Error("grid.outOfRange", $"The {field} value is outside the grid.", field));
            }

            var edge = x < _points[0] ? 0 : last;
            return Result<Bracket>.Success(new Bracket(edge, edge, 0.0));
        }

        var index = Array.BinarySearch(_points, x);
        if (index >= 0)
        {
            return Result<Bracket>.Success(new Bracket(index, index, 0.0));
        }

        // Not found: ~index is the first point above x. Inside the grid and not on a node,
        // so it is between 1 and last, and the point below it exists.
        var upper = ~index;
        var lower = upper - 1;
        var weight = (x - _points[lower]) / (_points[upper] - _points[lower]);

        return Result<Bracket>.Success(new Bracket(lower, upper, weight));
    }

    private static Result<GridAxis> Fail(string code, string message, string field) =>
        Result<GridAxis>.Failure(new Error(code, message, field));
}