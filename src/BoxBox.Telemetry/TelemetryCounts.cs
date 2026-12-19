namespace BoxBox.Telemetry;

public readonly record struct TelemetryCounts(
    long Received,
    long Dropped,
    long Parsed,
    long UnsupportedFormat,
    long TooShort,
    long WrongSize,
    long UnknownValue,
    long ParserError,
    long RecordingDropped,
    long RecordingFailed);
