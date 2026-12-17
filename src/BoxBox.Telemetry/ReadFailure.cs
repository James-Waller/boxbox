namespace BoxBox.Telemetry;

public enum ReadFailure
{
    TooShort,
    UnsupportedFormat,
    WrongSize,
    UnknownValue,
    ParserError,
}
