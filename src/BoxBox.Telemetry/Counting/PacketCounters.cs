namespace BoxBox.Telemetry.Counting;

internal sealed class PacketCounters
{
    private long _received;

    private long _dropped;

    private long _parsed;

    private long _unsupportedFormat;

    private long _tooShort;

    public void IncrementReceivedCount() => Interlocked.Increment(ref _received);

    public void IncrementDroppedCount() => Interlocked.Increment(ref _dropped);

    public void IncrementParsedCount() => Interlocked.Increment(ref _parsed);

    public void IncrementUnsupportedFormatCount() => Interlocked.Increment(ref _unsupportedFormat);

    public void IncrementTooShortCount() => Interlocked.Increment(ref _tooShort);

    public TelemetryCounts TakeSnapshot() =>
        new(
            Interlocked.Read(ref _received),
            Interlocked.Read(ref _dropped),
            Interlocked.Read(ref _parsed),
            Interlocked.Read(ref _unsupportedFormat),
            Interlocked.Read(ref _tooShort));
}
