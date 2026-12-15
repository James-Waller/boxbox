namespace BoxBox.Telemetry.Tests.Support;

internal sealed record ScheduledPacket(TimeSpan DueAt, byte[] Data);
