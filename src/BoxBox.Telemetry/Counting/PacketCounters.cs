namespace BoxBox.Telemetry.Counting;

internal sealed class PacketCounters
{
    private long _receivedCount;

    private long _droppedCount;

    private long _parsedCount;

    private long _unsupportedFormatCount;

    private long _tooShortCount;

    private long _wrongSizeCount;

    private long _unknownValueCount;

    private long _parserErrorCount;

    private long _recordingDroppedCount;

    private long _recordingFailedCount;

    public void IncrementReceivedCount() => Interlocked.Increment(ref _receivedCount);

    public void IncrementDroppedCount() => Interlocked.Increment(ref _droppedCount);

    public void IncrementParsedCount() => Interlocked.Increment(ref _parsedCount);

    public void IncrementRecordingDroppedCount() => Interlocked.Increment(ref _recordingDroppedCount);

    public void IncrementRecordingFailedCount() => Interlocked.Increment(ref _recordingFailedCount);

    public void IncrementFailureCount(ReadFailure failure) => Interlocked.Increment(ref GetFailureCount(failure));

    public TelemetryCounts TakeSnapshot() =>
        new(
            Interlocked.Read(ref _receivedCount),
            Interlocked.Read(ref _droppedCount),
            Interlocked.Read(ref _parsedCount),
            Interlocked.Read(ref _unsupportedFormatCount),
            Interlocked.Read(ref _tooShortCount),
            Interlocked.Read(ref _wrongSizeCount),
            Interlocked.Read(ref _unknownValueCount),
            Interlocked.Read(ref _parserErrorCount),
            Interlocked.Read(ref _recordingDroppedCount),
            Interlocked.Read(ref _recordingFailedCount));

    private ref long GetFailureCount(ReadFailure failure)
    {
        switch (failure)
        {
            case ReadFailure.TooShort:
                return ref _tooShortCount;
            case ReadFailure.UnsupportedFormat:
                return ref _unsupportedFormatCount;
            case ReadFailure.WrongSize:
                return ref _wrongSizeCount;
            case ReadFailure.UnknownValue:
                return ref _unknownValueCount;
            case ReadFailure.ParserError:
                return ref _parserErrorCount;
            default:
                throw new ArgumentOutOfRangeException(nameof(failure), failure, null);
        }
    }
}
