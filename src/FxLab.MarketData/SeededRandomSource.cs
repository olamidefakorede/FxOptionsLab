namespace FxLab.MarketData;

/// <summary>A deterministic standard-normal generator backed by a seeded <see cref="Random"/>.</summary>
public sealed class SeededRandomSource : IRandomSource
{
    private readonly Random _random;
    private bool _hasSpare;
    private double _spare;

    public SeededRandomSource(int seed)
    {
        _random = new Random(seed);
    }

    public double NextStandardNormal()
    {
        if (_hasSpare)
        {
            _hasSpare = false;
            return _spare;
        }

        var u1 = 1.0 - _random.NextDouble();
        var u2 = 1.0 - _random.NextDouble();
        var radius = Math.Sqrt(-2.0 * Math.Log(u1));
        var angle = 2.0 * Math.PI * u2;

        _spare = radius * Math.Sin(angle);
        _hasSpare = true;
        return radius * Math.Cos(angle);
    }
}