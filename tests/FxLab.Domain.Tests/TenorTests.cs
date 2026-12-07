namespace FxLab.Domain.Tests;

public class TenorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithZeroOrNegativeDays_Throws(int days)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Tenor(days));
    }

    [Fact]
    public void Create_WithPositiveDays_StoresDays()
    {
        Assert.Equal(30, new Tenor(30).Days);
    }

    [Fact]
    public void CompareTo_ShorterTenor_IsLess()
    {
        Assert.True(new Tenor(7).CompareTo(new Tenor(30)) < 0);
    }

    [Fact]
    public void ComparisonOperators_OrderByDays()
    {
        var week = new Tenor(7);
        var anotherWeek = new Tenor(7);
        var month = new Tenor(30);

        Assert.True(week < month);
        Assert.True(month > week);
        Assert.True(week <= anotherWeek);
        Assert.True(week <= month);
        Assert.True(month >= week);
        Assert.True(week >= anotherWeek);
        Assert.False(week > month);
        Assert.False(week < anotherWeek);
    }

    [Fact]
    public void Sort_OrdersTenorsAscending()
    {
        var tenors = new List<Tenor> { new(90), new(7), new(30) };

        tenors.Sort();

        Assert.Equal(new[] { 7, 30, 90 }, tenors.Select(t => t.Days).ToArray());
    }

    [Theory]
    [InlineData("1D", 1)]
    [InlineData("1W", 7)]
    [InlineData("2w", 14)]
    [InlineData("1M", 30)]
    [InlineData("3M", 90)]
    [InlineData("1Y", 365)]
    [InlineData(" 6m ", 180)]
    public void TryParse_ValidLabel_ReturnsExpectedDays(string label, int expectedDays)
    {
        Assert.True(Tenor.TryParse(label, out var tenor));
        Assert.Equal(expectedDays, tenor.Days);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("M")]
    [InlineData("0M")]
    [InlineData("-1M")]
    [InlineData("1X")]
    [InlineData("1.5M")]
    [InlineData("3 M")]
    [InlineData("99999999999Y")]   // too big for an int
    [InlineData("6000000Y")]       // fits an int, but the days overflow
    public void TryParse_InvalidLabel_ReturnsFalse(string? label)
    {
        Assert.False(Tenor.TryParse(label, out _));
    }

    [Fact]
    public void Parse_InvalidLabel_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => Tenor.Parse("abc"));
    }

    [Fact]
    public void ToString_RoundTripsThroughParse()
    {
        var tenor = new Tenor(90);

        Assert.Equal(tenor, Tenor.Parse(tenor.ToString()));
    }
}