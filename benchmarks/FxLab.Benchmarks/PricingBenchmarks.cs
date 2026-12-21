using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

using FxLab.Domain;
using FxLab.Pricing;

namespace FxLab.Benchmarks;

[MemoryDiagnoser]
[ShortRunJob]
public class PricingBenchmarks
{
    private readonly PricingInput _input = new(1.10, 1.15, 0.5, 0.04, 0.02, 0.08, OptionType.Call);
    private readonly GarmanKohlhagenModel _garmanKohlhagen = new();
    private readonly CrrBinomialModel _crr256 = new(256);
    private readonly CrrBinomialModel _crr2048 = new(2048);
    private readonly PricingEngine _engine;
    private readonly VanillaOption _option;

    public PricingBenchmarks()
    {
        var now = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        var pair = CurrencyPair.Parse("EURUSD");
        _option = VanillaOption.Create(
            pair,
            OptionType.Call,
            1.15m,
            now.AddDays(182),
            new Money(1_000_000m, pair.Base),
            Direction.Buy,
            now).Value;

        var registry = new PricingModelRegistry();
        registry.Register(_garmanKohlhagen);
        registry.Register(_crr256);

        _engine = new PricingEngine(
            registry,
            new FixedMarketData(),
            new FixedMarketData(),
            new FixedTimeProvider(now));
    }

    [Benchmark(Baseline = true)]
    public PricingResult GarmanKohlhagen_PriceAndGreeks() =>
        GarmanKohlhagen.Calculate(_input);

    [Benchmark]
    public PricingResult GarmanKohlhagenModel_PriceAndGreeks() =>
        _garmanKohlhagen.Calculate(_input);

    [Benchmark]
    public Result<PricingResult> PricingEngine_PriceAndGreeks() =>
        _engine.Price(_option, 1.10, GarmanKohlhagenModel.ModelName);

    [Benchmark]
    public PricingResult CrrBinomial_256Steps() =>
        _crr256.Calculate(_input);

    [Benchmark]
    public PricingResult CrrBinomial_2048Steps() =>
        _crr2048.Calculate(_input);

    private sealed class FixedMarketData : IVolSurface, IRateCurve
    {
        public Result<double> GetVol(CurrencyPair pair, Tenor tenor, double strike) =>
            Result<double>.Success(0.08);

        public Result<double> GetRate(Currency currency, Tenor tenor) =>
            Result<double>.Success(currency == new Currency("USD") ? 0.04 : 0.02);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}