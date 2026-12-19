namespace BoxBox.Telemetry.Receiving;

internal readonly record struct ReceivedPacket(ReadOnlyMemory<byte> Data, long StopwatchTimestamp, SessionStamp SessionStamp);
