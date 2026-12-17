namespace BoxBox.Telemetry;

public sealed class ReadFailedEventArgs(ReadFailure failure) : EventArgs
{
    public ReadFailure Failure { get; } = failure;

    public ushort? PacketFormat { get; init; }

    public byte? PacketId { get; init; }

    public int? PacketSizeBytes { get; init; }

    public int? CarIndex { get; init; }

    public string? FieldName { get; init; }

    public string? FieldValue { get; init; }

    public Exception? Error { get; init; }
}
