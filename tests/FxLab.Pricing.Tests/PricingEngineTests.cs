using FxLab.Domain;

namespace FxLab.Pricing.Tests;

public class PricingEngineTests
{
    [Fact]
    public void Price_ResolvesModelAndBuildsInputFromOptionMarketDataAndClock()
    {
        var model = new CapturingModel("test");
        var registry = new PricingModelRegistry();
        registry.Register(model);
        var surface = new FixedVolSurface(0.20);
        var rates = new FixedRateCurve(0.05, 0.02);
        var engine = new PricingEngine(registry, surface, rates, new FixedTimeProvider(TestData.Now));

        var result = engine.Price(TestData.Vanilla(expiryDays: 30), 1.10, "test");

        Assert.True(result.IsSuccess);
        Assert.Equal(1.10, model.Input.Spot);
        Assert.Equal(1.10, model.Input.Strike);
        Assert.Equal(30.0 / 365.0, model.Input.TimeToExpiry, 12);
        Assert.Equal(0.05, model.Input.DomesticRate);
        Assert.Equal(0.02, model.Input.ForeignRate);
        Assert.Equal(0.20, model.Input.Vol);
        Assert.Equal(OptionType.Call, model.Input.Type);
        Assert.Equal(new Tenor(30), surface.Tenor);
        Assert.Equal(new Tenor(30), rates.DomesticTenor);
        Assert.Equal(new Tenor(30), rates.ForeignTenor);
    }

    [Fact]
    public void Price_SelectsTheRegisteredModelByName()
    {
        var registry = new PricingModelRegistry();
        registry.Register(new GarmanKohlhagenModel());
        registry.Register(new CrrBinomialModel(512));
        var engine = new PricingEngine(
            registry,
            new FixedVolSurface(0.20),
            new FixedRateCurve(0.05, 0.02),
            new FixedTimeProvider(TestData.Now));

        var result = engine.Price(TestData.Vanilla(), 1.10, CrrBinomialModel.ModelName);

        Assert.True(result.IsSuccess);
        Assert.True(double.IsFinite(result.Value.Price));
    }

    [Fact]
    public void Price_UnknownModel_PropagatesRegistryError()
    {
        var engine = CreateEngine();

        var result = engine.Price(TestData.Vanilla(), 1.10, "missing");

        Assert.Equal("pricing.model.unknown", result.Error.Code);
    }

    [Fact]
    public void Price_UnsupportedOption_ReturnsFailure()
    {
        var registry = new PricingModelRegistry();
        registry.Register(new StubModel("unsupported", supports: false));
        var engine = CreateEngine(registry);

        var result = engine.Price(TestData.Vanilla(), 1.10, "unsupported");

        Assert.Equal("pricing.model.unsupported", result.Error.Code);
    }

    [Fact]
    public void Price_InvalidPricingInput_PropagatesValidationError()
    {
        var engine = CreateEngine();

        var result = engine.Price(TestData.Vanilla(), double.NaN, GarmanKohlhagenModel.ModelName);

        Assert.Equal("pricing.spot.invalid", result.Error.Code);
    }

    [Fact]
    public void Price_ExpiredOption_ReturnsFailure()
    {
        var registry = new PricingModelRegistry();
        registry.Register(new GarmanKohlhagenModel());
        var engine = new PricingEngine(
            registry,
            new FixedVolSurface(0.20),
            new FixedRateCurve(0.05, 0.02),
            new FixedTimeProvider(TestData.Now.AddDays(31)));

        var result = engine.Price(TestData.Vanilla(expiryDays: 30), 1.10, GarmanKohlhagenModel.ModelName);

        Assert.Equal("pricing.option.expired", result.Error.Code);
    }

    private static PricingEngine CreateEngine(PricingModelRegistry? registry = null)
    {
        registry ??= new PricingModelRegistry();
        registry.Register(new GarmanKohlhagenModel());

        return new PricingEngine(
            registry,
            new FixedVolSurface(0.20),
            new FixedRateCurve(0.05, 0.02),
            new FixedTimeProvider(TestData.Now));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FixedVolSurface(double vol) : IVolSurface
    {
        public Tenor Tenor { get; private set; }

        public Result<double> GetVol(CurrencyPair pair, Tenor tenor, double strike)
        {
            Tenor = tenor;
            return Result<double>.Success(vol);
        }
    }

    private sealed class FixedRateCurve(double domestic, double foreign) : IRateCurve
    {
        public Tenor DomesticTenor { get; private set; }
        public Tenor ForeignTenor { get; private set; }

        public Result<double> GetRate(Currency currency, Tenor tenor)
        {
            if (currency == new Currency("USD"))
            {
                DomesticTenor = tenor;
                return Result<double>.Success(domestic);
            }

            ForeignTenor = tenor;
            return Result<double>.Success(foreign);
        }
    }

    private sealed class CapturingModel(string name) : IPricingModel
    {
        public string Name { get; } = name;

        public PricingInput Input { get; private set; }

        public bool Supports(IOption option) => option is VanillaOption;

        public PricingResult Calculate(in PricingInput input)
        {
            Input = input;
            return new PricingResult(1.0, 0.5, 0.1, 0.2, -0.1);
        }
    }
}