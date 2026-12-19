namespace BoxBox.Telemetry.Replaying;

internal readonly record struct PacedPacket(ReadOnlyMemory<byte> Data, long StopwatchTimestamp);
