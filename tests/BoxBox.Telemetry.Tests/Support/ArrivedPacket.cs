namespace BoxBox.Telemetry.Tests.Support;

internal sealed record ArrivedPacket(TimeSpan Elapsed, byte[] Data);
