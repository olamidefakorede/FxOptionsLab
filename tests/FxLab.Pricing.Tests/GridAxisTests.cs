using static FxLab.Pricing.Tests.Tolerance;

namespace FxLab.Pricing.Tests;

public class GridAxisTests
{
    private static GridAxis Axis124() => GridAxis.Create(new[] { 1.0, 2.0, 4.0 }, "x").Value;

    // ---- Create ----

    [Fact]
    public void Create_WithValidPoints_ExposesCountMinAndMax()
    {
        var axis = Axis124();

        Assert.Equal(3, axis.Count);
        Assert.Equal(1.0, axis.Min);
        Assert.Equal(4.0, axis.Max);
    }

    [Fact]
    public void Create_WithNoPoints_Fails()
    {
        var result = GridAxis.Create(Array.Empty<double>(), "tenor");

        Assert.False(result.IsSuccess);
        Assert.Equal("grid.axis.empty", result.Error.Code);
        Assert.Equal("tenor", result.Error.Field);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Create_WithANonFinitePoint_Fails(double bad)
    {
        var result = GridAxis.Create(new[] { 1.0, bad, 3.0 }, "tenor");

        Assert.False(result.IsSuccess);
        Assert.Equal("grid.axis.notFinite", result.Error.Code);
    }

    [Theory]
    [InlineData(new[] { 1.0, 1.0 })]
    [InlineData(new[] { 2.0, 1.0 })]
    [InlineData(new[] { 1.0, 3.0, 2.0 })]
    public void Create_WithPointsNotStrictlyAscending_Fails(double[] points)
    {
        var result = GridAxis.Create(points, "strike");

        Assert.False(result.IsSuccess);
        Assert.Equal("grid.axis.notAscending", result.Error.Code);
        Assert.Equal("strike", result.Error.Field);
    }

    [Fact]
    public void Create_CopiesThePoints_SoLaterChangesToTheSourceDoNotMatter()
    {
        var points = new List<double> { 1.0, 2.0, 4.0 };
        var axis = GridAxis.Create(points, "x").Value;

        points[1] = 100.0;

        Assert.Equal(new Bracket(1, 1, 0.0), axis.Locate(2.0, OutOfRangePolicy.Reject, "x").Value);
    }

    // ---- Locate ----

    [Theory]
    [InlineData(1.0, 0)]
    [InlineData(2.0, 1)]
    [InlineData(4.0, 2)]
    public void Locate_AtAnExactNode_ReturnsThatNodeWithZeroWeight(double x, int node)
    {
        var bracket = Axis124().Locate(x, OutOfRangePolicy.Reject, "x").Value;

        Assert.Equal(new Bracket(node, node, 0.0), bracket);
    }

    [Theory]
    [InlineData(1.5, 0, 1, 0.5)]
    [InlineData(3.0, 1, 2, 0.5)]
    [InlineData(1.25, 0, 1, 0.25)]
    [InlineData(3.5, 1, 2, 0.75)]
    public void Locate_BetweenNodes_ReturnsTheNeighboursAndTheFractionAlong(
        double x, int lower, int upper, double weight)
    {
        var bracket = Axis124().Locate(x, OutOfRangePolicy.Reject, "x").Value;

        Assert.Equal(lower, bracket.Lower);
        Assert.Equal(upper, bracket.Upper);
        Close(weight, bracket.Weight, absolute: 1e-12);
    }

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(10.0, 2)]
    public void Locate_OutsideTheGrid_WithClamp_ReturnsTheNearestEdge(double x, int edge)
    {
        var bracket = Axis124().Locate(x, OutOfRangePolicy.Clamp, "x").Value;

        Assert.Equal(new Bracket(edge, edge, 0.0), bracket);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(10.0)]
    public void Locate_OutsideTheGrid_WithReject_Fails(double x)
    {
        var result = Axis124().Locate(x, OutOfRangePolicy.Reject, "tenor");

        Assert.False(result.IsSuccess);
        Assert.Equal("grid.outOfRange", result.Error.Code);
        Assert.Equal("tenor", result.Error.Field);
    }

    [Fact]
    public void Locate_AtTheEdges_WithReject_Succeeds()
    {
        var axis = Axis124();

        Assert.True(axis.Locate(1.0, OutOfRangePolicy.Reject, "x").IsSuccess);
        Assert.True(axis.Locate(4.0, OutOfRangePolicy.Reject, "x").IsSuccess);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Locate_WithANonFiniteQuery_FailsEvenWhenClamping(double x)
    {
        var result = Axis124().Locate(x, OutOfRangePolicy.Clamp, "x");

        Assert.False(result.IsSuccess);
        Assert.Equal("grid.query.notFinite", result.Error.Code);
    }

    [Fact]
    public void SinglePointAxis_ReturnsThePoint_ForItselfAndWhenClamping()
    {
        var axis = GridAxis.Create(new[] { 5.0 }, "x").Value;

        Assert.Equal(new Bracket(0, 0, 0.0), axis.Locate(5.0, OutOfRangePolicy.Reject, "x").Value);
        Assert.Equal(new Bracket(0, 0, 0.0), axis.Locate(9.0, OutOfRangePolicy.Clamp, "x").Value);
    }

    [Fact]
    public void SinglePointAxis_RejectsOtherQueries_WhenRejecting()
    {
        var axis = GridAxis.Create(new[] { 5.0 }, "x").Value;

        Assert.Equal("grid.outOfRange", axis.Locate(9.0, OutOfRangePolicy.Reject, "x").Error.Code);
    }

    [Property]
    public bool Locate_AlwaysBracketsTheQuery_WithAWeightBetweenZeroAndOne(byte b)
    {
        double[] points = [1.0, 2.0, 4.0];
        var x = 1.0 + b / 255.0 * 3.0;

        var bracket = GridAxis.Create(points, "x").Value.Locate(x, OutOfRangePolicy.Reject, "x").Value;

        return points[bracket.Lower] <= x && x <= points[bracket.Upper]
            && bracket.Weight >= 0.0 && bracket.Weight <= 1.0;
    }
}