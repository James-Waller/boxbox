namespace BoxBox.Telemetry.Tests.Support;

public sealed record ScheduledPacket(TimeSpan DueAt, byte[] Data);
