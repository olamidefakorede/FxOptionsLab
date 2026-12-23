using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

using FxLab.Domain;

namespace FxLab.MarketData;

/// <summary>
/// Fans incoming ticks out to bounded per-subscriber channels. When a subscriber is full,
/// its oldest buffered tick is discarded so the newest market data remains available.
/// </summary>
public sealed class MarketDataDistributor : IMarketDataFeed, IAsyncDisposable
{
    private const int DefaultInboundCapacity = 1024;
    private const int DefaultSubscriberCapacity = 64;

    private readonly Channel<Tick> _inbound;
    private readonly ConcurrentDictionary<long, Subscriber> _subscribers = new();
    private readonly ISnapshotCache _snapshotCache;
    private readonly MarketDataMetrics _metrics;
    private readonly int _subscriberCapacity;
    private readonly object _lifecycleGate = new();
    private readonly Task _pump;
    private long _nextSubscriberId;
    private int _disposed;

    public MarketDataDistributor(
        ISnapshotCache? snapshotCache = null,
        MarketDataMetrics? metrics = null,
        int inboundCapacity = DefaultInboundCapacity,
        int subscriberCapacity = DefaultSubscriberCapacity)
    {
        if (inboundCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(inboundCapacity));
        }

        if (subscriberCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(subscriberCapacity));
        }

        _snapshotCache = snapshotCache ?? new SnapshotCache();
        _metrics = metrics ?? new MarketDataMetrics();
        _subscriberCapacity = subscriberCapacity;
        _inbound = Channel.CreateBounded<Tick>(new BoundedChannelOptions(inboundCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false,
        });
        _pump = PumpAsync();
    }

    public Task Completion => _pump;

    public IMetrics Metrics => _metrics;

    public ValueTask WriteAsync(Tick tick, CancellationToken cancellationToken = default)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            throw new ObjectDisposedException(nameof(MarketDataDistributor));
        }

        if (tick.Pair == default)
        {
            throw new ArgumentException("A valid tick is required.", nameof(tick));
        }

        return _inbound.Writer.WriteAsync(tick, cancellationToken);
    }

    public IMarketDataSubscription Subscribe(IReadOnlyCollection<CurrencyPair> pairs)
    {
        ArgumentNullException.ThrowIfNull(pairs);
        if (pairs.Count == 0)
        {
            throw new ArgumentException("At least one currency pair is required.", nameof(pairs));
        }

        if (pairs.Any(pair => pair == default))
        {
            throw new ArgumentException("Every subscription currency pair must be valid.", nameof(pairs));
        }

        lock (_lifecycleGate)
        {
            ObjectDisposedException.ThrowIf(_disposed != 0, this);

            var id = Interlocked.Increment(ref _nextSubscriberId);
            var subscription = new Subscriber(
                id,
                new HashSet<CurrencyPair>(pairs),
                _subscriberCapacity,
                _metrics,
                Unsubscribe);
            _subscribers[id] = subscription;
            return subscription;
        }
    }

    public MarketSnapshot GetSnapshot() => _snapshotCache.GetSnapshot();

    public async ValueTask DisposeAsync()
    {
        lock (_lifecycleGate)
        {
            if (_disposed == 0)
            {
                Volatile.Write(ref _disposed, 1);
                _inbound.Writer.TryComplete();
            }
        }

        await _pump.ConfigureAwait(false);
    }

    private async Task PumpAsync()
    {
        try
        {
            await foreach (var tick in _inbound.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                _metrics.RecordTickIn();
                _snapshotCache.Update(tick);

                foreach (var subscriber in _subscribers.Values)
                {
                    if (subscriber.Accepts(tick.Pair))
                    {
                        subscriber.TryWrite(tick);
                    }
                }
            }
        }
        finally
        {
            _inbound.Writer.TryComplete();
            foreach (var (id, subscriber) in _subscribers.ToArray())
            {
                if (_subscribers.TryRemove(id, out _))
                {
                    subscriber.Complete();
                }
            }
        }
    }

    private void Unsubscribe(long id) => _subscribers.TryRemove(id, out _);

    private sealed class Subscriber : IMarketDataSubscription
    {
        private readonly long _id;
        private readonly HashSet<CurrencyPair> _pairs;
        private readonly Channel<Tick> _channel;
        private readonly Action<long> _unsubscribe;
        private int _readerStarted;
        private int _disposed;

        public Subscriber(
            long id,
            HashSet<CurrencyPair> pairs,
            int capacity,
            MarketDataMetrics metrics,
            Action<long> unsubscribe)
        {
            _id = id;
            _pairs = pairs;
            _unsubscribe = unsubscribe;
            _channel = Channel.CreateBounded<Tick>(new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = true,
                AllowSynchronousContinuations = false,
            }, _ => metrics.RecordTickDropped());
        }

        public bool Accepts(CurrencyPair pair) => _pairs.Contains(pair);

        public bool TryWrite(Tick tick) => _channel.Writer.TryWrite(tick);

        public void Complete() => _channel.Writer.TryComplete();

        public async IAsyncEnumerable<Tick> ReadAllAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (Interlocked.CompareExchange(ref _readerStarted, 1, 0) != 0)
            {
                throw new InvalidOperationException("A subscription supports one reader.");
            }

            try
            {
                await foreach (var tick in _channel.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
                {
                    yield return tick;
                }
            }
            finally
            {
                await DisposeAsync().ConfigureAwait(false);
            }
        }

        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                _unsubscribe(_id);
                _channel.Writer.TryComplete();
            }

            return ValueTask.CompletedTask;
        }
    }
}