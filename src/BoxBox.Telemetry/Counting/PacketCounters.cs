namespace BoxBox.Telemetry.Counting;

internal sealed class PacketCounters
{
    private long _receivedCount;

    private long _droppedCount;

    private long _parsedCount;

    private long _unsupportedFormatCount;

    private long _tooShortCount;

    public void IncrementReceivedCount() => Interlocked.Increment(ref _receivedCount);

    public void IncrementDroppedCount() => Interlocked.Increment(ref _droppedCount);

    public void IncrementParsedCount() => Interlocked.Increment(ref _parsedCount);

    public void IncrementUnsupportedFormatCount() => Interlocked.Increment(ref _unsupportedFormatCount);

    public void IncrementTooShortCount() => Interlocked.Increment(ref _tooShortCount);

    public TelemetryCounts TakeSnapshot() =>
        new(
            Interlocked.Read(ref _receivedCount),
            Interlocked.Read(ref _droppedCount),
            Interlocked.Read(ref _parsedCount),
            Interlocked.Read(ref _unsupportedFormatCount),
            Interlocked.Read(ref _tooShortCount));
}
