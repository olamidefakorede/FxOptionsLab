namespace FxLab.Pricing.Tests;

public class PricingModelRegistryTests
{
    [Fact]
    public void Register_UsesTheModelNameAsTheKey()
    {
        var registry = new PricingModelRegistry();
        var model = new GarmanKohlhagenModel();

        var registered = registry.Register(model);

        Assert.True(registered.IsSuccess);
        Assert.Same(model, registry.Resolve("GarmanKohlhagen").Value);
    }

    [Fact]
    public void Resolve_IgnoresCase()
    {
        var registry = new PricingModelRegistry();
        registry.Register(new GarmanKohlhagenModel());

        Assert.True(registry.Resolve("garmankohlhagen").IsSuccess);
    }

    [Fact]
    public void Register_TheSameNameTwice_Fails()
    {
        var registry = new PricingModelRegistry();
        registry.Register(new StubModel("Binomial"));

        var second = registry.Register(new StubModel("binomial"));

        Assert.False(second.IsSuccess);
        Assert.Equal("pricing.model.duplicate", second.Error.Code);
        Assert.Equal("model", second.Error.Field);
    }

    [Fact]
    public void Resolve_AnUnknownName_Fails()
    {
        var result = new PricingModelRegistry().Resolve("Heston");

        Assert.False(result.IsSuccess);
        Assert.Equal("pricing.model.unknown", result.Error.Code);
    }

    [Fact]
    public void Register_ANullModel_ThrowsBecauseItIsABug()
    {
        Assert.Throws<ArgumentNullException>(() => new PricingModelRegistry().Register(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_AModelWithoutAName_Fails(string name)
    {
        var result = new PricingModelRegistry().Register(new StubModel(name));

        Assert.False(result.IsSuccess);
        Assert.Equal("pricing.model.name.invalid", result.Error.Code);
        Assert.Equal("name", result.Error.Field);
    }

    [Fact]
    public void SeveralModels_CanLiveSideBySide()
    {
        var registry = new PricingModelRegistry();
        registry.Register(new GarmanKohlhagenModel());
        registry.Register(new StubModel("Binomial"));

        Assert.Equivalent(new[] { "GarmanKohlhagen", "Binomial" }, registry.GetKeys());
    }
}