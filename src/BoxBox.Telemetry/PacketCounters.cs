namespace BoxBox.Telemetry;

internal sealed class PacketCounters
{
    private long _received;

    private long _dropped;

    private long _parsed;

    private long _unsupportedFormat;

    private long _tooShort;

    public void CountReceived() => Interlocked.Increment(ref _received);

    public void CountDropped() => Interlocked.Increment(ref _dropped);

    public void CountParsed() => Interlocked.Increment(ref _parsed);

    public void CountUnsupportedFormat() => Interlocked.Increment(ref _unsupportedFormat);

    public void CountTooShort() => Interlocked.Increment(ref _tooShort);

    public TelemetryCounts Snapshot() =>
        new(
            Interlocked.Read(ref _received),
            Interlocked.Read(ref _dropped),
            Interlocked.Read(ref _parsed),
            Interlocked.Read(ref _unsupportedFormat),
            Interlocked.Read(ref _tooShort));
}
