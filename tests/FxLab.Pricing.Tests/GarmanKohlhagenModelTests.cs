using FxLab.Domain;

using static FxLab.Pricing.Tests.Tolerance;

namespace FxLab.Pricing.Tests;

public class GarmanKohlhagenModelTests
{
    private static readonly PricingInput Sample = new(1.10, 1.15, 0.5, 0.04, 0.02, 0.08, OptionType.Call);

    [Fact]
    public void Name_IsGarmanKohlhagen()
    {
        Assert.Equal("GarmanKohlhagen", new GarmanKohlhagenModel().Name);
        Assert.Equal("GarmanKohlhagen", GarmanKohlhagenModel.ModelName);
    }

    [Fact]
    public void Supports_AVanillaOption()
    {
        Assert.True(new GarmanKohlhagenModel().Supports(TestData.Vanilla()));
    }

    [Fact]
    public void Supports_NothingElse()
    {
        Assert.False(new GarmanKohlhagenModel().Supports(new UnsupportedOption()));
    }

    [Fact]
    public void Supports_ANullOption_ThrowsBecauseItIsABug()
    {
        Assert.Throws<ArgumentNullException>(() => new GarmanKohlhagenModel().Supports(null!));
    }

    [Theory]
    [InlineData(OptionType.Call)]
    [InlineData(OptionType.Put)]
    public void Calculate_GivesExactlyWhatTheFormulaGives(OptionType type)
    {
        IPricingModel model = new GarmanKohlhagenModel();
        var input = Sample with { Type = type };

        Assert.Equal(GarmanKohlhagen.Calculate(input), model.Calculate(input));
    }

    [Fact]
    public void Calculate_MatchesTheHighPrecisionReferencePrice()
    {
        IPricingModel model = new GarmanKohlhagenModel();

        Close(0.010415273191030708, model.Calculate(Sample).Price, absolute: 1e-12);
    }

    [Fact]
    public void Calculate_WithAnUndefinedOptionType_ThrowsBecauseItIsABug()
    {
        var input = Sample with { Type = (OptionType)99 };

        Assert.Throws<ArgumentOutOfRangeException>(() => new GarmanKohlhagenModel().Calculate(input));
    }
}