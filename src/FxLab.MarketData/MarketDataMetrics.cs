using System.Threading;

namespace FxLab.MarketData;

/// <summary>Thread-safe counters for distributed and dropped ticks.</summary>
public sealed class MarketDataMetrics : IMetrics
{
    private long _ticksIn;
    private long _ticksDropped;

    public long TicksIn => Interlocked.Read(ref _ticksIn);

    public long TicksDropped => Interlocked.Read(ref _ticksDropped);

    internal void RecordTickIn() => Interlocked.Increment(ref _ticksIn);

    internal void RecordTickDropped() => Interlocked.Increment(ref _ticksDropped);
}