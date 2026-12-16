using BoxBox.Domain.Updates;
using BoxBox.Telemetry;

namespace BoxBox.Live;

internal sealed partial class FailureLog(ILogger<FailureLog> logger)
{
    private readonly HashSet<FailureKind> _recordedKinds = [];

    private ulong? _recordedSessionId;

    public void LogReadFailure(ReadFailedEventArgs failure, ulong? sessionId)
    {
        ArgumentNullException.ThrowIfNull(failure);

        LogLevel level = TryRecordFirst(new FailureKind.Read(failure.Failure, failure.PacketId, failure.FieldName), sessionId)
            ? LogLevel.Warning
            : LogLevel.Debug;

        switch (failure.Failure)
        {
            case ReadFailure.TooShort:
                LogTooShort(logger, level, failure.PacketSizeBytes);
                break;
            case ReadFailure.UnsupportedFormat:
                LogUnsupportedFormat(logger, level, failure.PacketFormat);
                break;
            case ReadFailure.WrongSize:
                LogWrongSize(logger, level, failure.PacketId, failure.PacketFormat, failure.PacketSizeBytes);
                break;
            case ReadFailure.UnknownValue:
                LogUnknownValue(logger, level, failure.FieldName, failure.FieldValue, failure.CarIndex, failure.PacketId);
                break;
            case ReadFailure.ParserError:
                LogParserError(logger, level, failure.Error, failure.PacketFormat);
                break;
            default:
                LogOtherFailure(logger, level, failure.Error, failure.Failure);
                break;
        }
    }

    public void LogApplyFailure(SessionUpdate update, Exception error, ulong? sessionId)
    {
        ArgumentNullException.ThrowIfNull(update);

        LogLevel level = TryRecordFirst(new FailureKind.Apply(), sessionId) ? LogLevel.Warning : LogLevel.Debug;
        LogApplyFailed(logger, level, error, update.GetType().Name);
    }

    private bool TryRecordFirst(FailureKind kind, ulong? sessionId)
    {
        if (sessionId != _recordedSessionId)
        {
            _recordedKinds.Clear();
            _recordedSessionId = sessionId;
        }

        return _recordedKinds.Add(kind);
    }

    [LoggerMessage(Message = "Skipped a packet of {PacketSizeBytes} bytes, too short to read")]
    private static partial void LogTooShort(ILogger logger, LogLevel level, int? packetSizeBytes);

    [LoggerMessage(Message = "Skipped a packet in format {PacketFormat}, which BoxBox doesn't read. Set the game's UDP format to 2026")]
    private static partial void LogUnsupportedFormat(ILogger logger, LogLevel level, ushort? packetFormat);

    [LoggerMessage(Message = "Skipped packet {PacketId} in format {PacketFormat}, as its {PacketSizeBytes} bytes aren't the size the spec gives")]
    private static partial void LogWrongSize(ILogger logger, LogLevel level, byte? packetId, ushort? packetFormat, int? packetSizeBytes);

    [LoggerMessage(Message = "Read {FieldName} as {FieldValue} for car {CarIndex} in packet {PacketId}, which the spec doesn't define, so it's left empty")]
    private static partial void LogUnknownValue(ILogger logger, LogLevel level, string? fieldName, string? fieldValue, int? carIndex, byte? packetId);

    [LoggerMessage(Message = "Skipped a packet in format {PacketFormat}, as its parser failed")]
    private static partial void LogParserError(ILogger logger, LogLevel level, Exception? exception, ushort? packetFormat);

    [LoggerMessage(Message = "Reading the game's telemetry failed with {Failure}")]
    private static partial void LogOtherFailure(ILogger logger, LogLevel level, Exception? exception, ReadFailure failure);

    [LoggerMessage(Message = "Skipped a {UpdateType}, as applying it to the live session failed")]
    private static partial void LogApplyFailed(ILogger logger, LogLevel level, Exception exception, string updateType);

    private abstract record FailureKind
    {
        internal sealed record Read(ReadFailure Failure, byte? PacketId, string? FieldName) : FailureKind;

        internal sealed record Apply : FailureKind;
    }
}
