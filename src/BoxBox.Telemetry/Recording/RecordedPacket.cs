namespace BoxBox.Telemetry.Recording;

internal readonly record struct RecordedPacket(TimeSpan Elapsed, ReadOnlyMemory<byte> Data);
