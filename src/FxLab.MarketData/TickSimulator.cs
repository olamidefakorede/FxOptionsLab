using FxLab.Domain;

namespace FxLab.MarketData;

/// <summary>Produces seeded geometric-Brownian-motion spot ticks at a configured interval.</summary>
public sealed class TickSimulator : IAsyncDisposable
{
    private const double SecondsPerYear = 365.0 * 24.0 * 60.0 * 60.0;

    private readonly TickSimulatorOptions _options;
    private readonly PairState[] _pairs;
    private readonly Func<Tick, CancellationToken, ValueTask> _publishAsync;
    private readonly IRandomSource _randomSource;
    private readonly TimeProvider _timeProvider;
    private readonly CancellationTokenSource _stop = new();
    private CancellationTokenSource? _linkedStop;
    private Task _completion = Task.CompletedTask;
    private int _started;
    private int _disposed;

    public TickSimulator(
        TickSimulatorOptions options,
        Func<Tick, CancellationToken, ValueTask> publishAsync,
        IRandomSource? randomSource = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(options.Pairs);
        ArgumentNullException.ThrowIfNull(publishAsync);

        if (options.TickInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Tick interval must be positive.");
        }

        if (options.Pairs.Count == 0)
        {
            throw new ArgumentException("At least one simulated pair is required.", nameof(options));
        }

        if (options.SpreadFraction < 0m || options.SpreadFraction >= 2m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "Spread fraction must be greater than or equal to zero and less than two.");
        }

        var seenPairs = new HashSet<CurrencyPair>();
        _pairs = new PairState[options.Pairs.Count];
        for (var index = 0; index < options.Pairs.Count; index++)
        {
            var pair = options.Pairs[index];
            if (pair.Pair == default || !seenPairs.Add(pair.Pair))
            {
                throw new ArgumentException("Simulated currency pairs must be valid and unique.", nameof(options));
            }

            if (pair.InitialMid <= 0m
                || !double.IsFinite(pair.Drift)
                || !double.IsFinite(pair.Volatility)
                || pair.Volatility < 0.0)
            {
                throw new ArgumentException("Pair parameters must have a positive initial mid and finite drift/volatility.", nameof(options));
            }

            _pairs[index] = new PairState(pair);
        }

        _options = options;
        _publishAsync = publishAsync;
        _randomSource = randomSource ?? new SeededRandomSource(options.Seed);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>The task running the simulator, or a completed task before it is started.</summary>
    public Task Completion => _completion;

    /// <summary>Starts the periodic simulation loop.</summary>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (Interlocked.CompareExchange(ref _started, 1, 0) != 0)
        {
            throw new InvalidOperationException("The simulator can only be started once.");
        }

        _linkedStop = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token, cancellationToken);
        _completion = RunAsync(_linkedStop.Token);
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            await _completion.ConfigureAwait(false);
            return;
        }

        _stop.Cancel();
        try
        {
            await _completion.ConfigureAwait(false);
        }
        finally
        {
            _linkedStop?.Dispose();
            _stop.Dispose();
        }
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        var previousTimestamp = _timeProvider.GetTimestamp();
        using var timer = new PeriodicTimer(_options.TickInterval, _timeProvider);

        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                var timestamp = _timeProvider.GetUtcNow();
                var currentTimestamp = _timeProvider.GetTimestamp();
                var elapsedSeconds = _timeProvider.GetElapsedTime(previousTimestamp, currentTimestamp).TotalSeconds;
                if (elapsedSeconds <= 0.0)
                {
                    throw new InvalidOperationException("The time provider did not advance between ticks.");
                }

                var elapsedYears = elapsedSeconds / SecondsPerYear;
                var rootTime = Math.Sqrt(elapsedYears);
                foreach (var pair in _pairs)
                {
                    var shock = _randomSource.NextStandardNormal();
                    var exponent = (pair.Drift - 0.5 * pair.Volatility * pair.Volatility) * elapsedYears
                                   + pair.Volatility * rootTime * shock;
                    var nextMid = pair.Mid * Math.Exp(exponent);
                    if (!double.IsFinite(nextMid) || nextMid <= 0.0 || nextMid > (double)decimal.MaxValue)
                    {
                        throw new InvalidOperationException($"The simulated mid for {pair.Pair} is outside the decimal range.");
                    }

                    pair.Mid = nextMid;
                    var mid = (decimal)nextMid;
                    var halfSpread = mid * _options.SpreadFraction / 2m;
                    var tick = new Tick(
                        pair.Pair,
                        mid - halfSpread,
                        mid + halfSpread,
                        timestamp);
                    await _publishAsync(tick, cancellationToken).ConfigureAwait(false);
                }

                previousTimestamp = currentTimestamp;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private sealed class PairState(SimulatedPair options)
    {
        public CurrencyPair Pair { get; } = options.Pair;
        public double Mid { get; set; } = (double)options.InitialMid;
        public double Drift { get; } = options.Drift;
        public double Volatility { get; } = options.Volatility;
    }
}