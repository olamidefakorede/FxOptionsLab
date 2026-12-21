using FxLab.Domain;

namespace FxLab.Pricing.Tests;

public class CrrBinomialModelTests
{
    private static readonly PricingInput Sample =
        new(1.10, 1.15, 0.5, 0.04, 0.02, 0.08, OptionType.Call);

    [Theory]
    [InlineData(OptionType.Call)]
    [InlineData(OptionType.Put)]
    public void Calculate_ConvergesToGarmanKohlhagenAsStepsGrow(OptionType type)
    {
        var input = Sample with { Type = type };
        var reference = GarmanKohlhagen.Calculate(input).Price;
        var coarse = Math.Abs(new CrrBinomialModel(64).Calculate(input).Price - reference);
        var fine = Math.Abs(new CrrBinomialModel(2048).Calculate(input).Price - reference);

        Assert.True(fine < coarse, $"Expected finer tree error {fine} to be below coarse tree error {coarse}.");
        Assert.InRange(fine, 0.0, 0.001);
    }

    [Fact]
    public void Calculate_ReturnsFinitePriceAndGreeks()
    {
        var result = new CrrBinomialModel().Calculate(Sample);

        Assert.True(double.IsFinite(result.Price));
        Assert.True(double.IsFinite(result.Delta));
        Assert.True(double.IsFinite(result.Gamma));
        Assert.True(double.IsFinite(result.Vega));
        Assert.True(double.IsFinite(result.Theta));
    }

    [Fact]
    public void Calculate_AtExpiry_ReturnsIntrinsicValue()
    {
        var input = Sample with { TimeToExpiry = 0.0 };

        var result = new CrrBinomialModel().Calculate(input);

        Assert.Equal(0.0, result.Price);
        Assert.Equal(0.0, result.Delta);
        Assert.Equal(0.0, result.Gamma);
        Assert.Equal(0.0, result.Vega);
        Assert.Equal(0.0, result.Theta);
    }

    [Fact]
    public void Constructor_RequiresAtLeastTwoSteps()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CrrBinomialModel(1));
    }

    [Fact]
    public void Constructor_RejectsExcessiveStepCount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CrrBinomialModel(CrrBinomialModel.MaximumSteps + 1));
    }
}