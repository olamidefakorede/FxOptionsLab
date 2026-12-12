namespace FxLab.Domain.Tests;

public class GreeksTests
{
    private static Greeks Sample() => new(0.55m, 0.02m, 1200m, -35m);

    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        Assert.Equal(Sample(), Sample());
    }

    [Fact]
    public void With_ChangesOnlyTheNamedValue_AndLeavesOriginalUntouched()
    {
        var original = Sample();

        var changed = original with { Delta = 0.60m };

        Assert.Equal(0.60m, changed.Delta);
        Assert.Equal(original.Gamma, changed.Gamma);
        Assert.Equal(original.Vega, changed.Vega);
        Assert.Equal(original.Theta, changed.Theta);
        Assert.Equal(0.55m, original.Delta);
    }
}