using BoxBox.Domain;
using BoxBox.Telemetry.Formats.Format2026;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class StubParser(ParsePacket parse) : IPacketParser
{
    public ushort PacketFormat => 2026;

    public int HeaderSizeBytes => PacketHeader.SizeBytes;

    public SessionUpdate? Parse(ReadOnlySpan<byte> packet, ReportReadFailure report) => parse(report);
}
