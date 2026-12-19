using System.Reflection;

using FxLab.Domain;

namespace FxLab.Pricing.Tests;

public class PricingTypesTests
{
    private static PricingInput Sample() =>
        new(1.10, 1.15, 0.5, 0.04, 0.02, 0.08, OptionType.Call);

    [Fact]
    public void PricingInput_ExposesValues()
    {
        var input = Sample();

        Assert.Equal(1.10, input.Spot);
        Assert.Equal(1.15, input.Strike);
        Assert.Equal(0.5, input.TimeToExpiry);
        Assert.Equal(0.04, input.DomesticRate);
        Assert.Equal(0.02, input.ForeignRate);
        Assert.Equal(0.08, input.Vol);
        Assert.Equal(OptionType.Call, input.Type);
    }

    [Fact]
    public void PricingInput_EqualValues_AreEqualAndHashAlike()
    {
        var a = Sample();
        var b = Sample();

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void PricingInput_With_ChangesOnlyTheNamedField()
    {
        var original = Sample();
        var shifted = original with { Strike = 1.20 };

        Assert.Equal(1.20, shifted.Strike);
        Assert.Equal(1.15, original.Strike);
        Assert.Equal(original.Spot, shifted.Spot);
        Assert.Equal(original.Vol, shifted.Vol);
        Assert.NotEqual(original, shifted);
    }

    [Fact]
    public void PricingInput_IsImmutable()
    {
        var fields = typeof(PricingInput).GetFields(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        Assert.NotEmpty(fields);
        Assert.All(fields, field => Assert.True(field.IsInitOnly, field.Name));
    }

    [Fact]
    public void PricingResult_ExposesValues()
    {
        var result = new PricingResult(0.05, 0.5, 4.0, 0.4, -0.01);

        Assert.Equal(0.05, result.Price);
        Assert.Equal(0.5, result.Delta);
        Assert.Equal(4.0, result.Gamma);
        Assert.Equal(0.4, result.Vega);
        Assert.Equal(-0.01, result.Theta);
    }

    [Fact]
    public void PricingResult_EqualValues_AreEqual_AndWithChangesOneField()
    {
        var a = new PricingResult(0.05, 0.5, 4.0, 0.4, -0.01);
        var b = new PricingResult(0.05, 0.5, 4.0, 0.4, -0.01);
        var changed = a with { Delta = 0.6 };

        Assert.Equal(a, b);
        Assert.NotEqual(a, changed);
        Assert.Equal(0.5, a.Delta);
        Assert.Equal(0.6, changed.Delta);
    }

    [Fact]
    public void PricingResult_IsImmutable()
    {
        var fields = typeof(PricingResult).GetFields(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        Assert.NotEmpty(fields);
        Assert.All(fields, field => Assert.True(field.IsInitOnly, field.Name));
    }
}