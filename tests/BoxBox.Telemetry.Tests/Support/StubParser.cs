using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Formats.Format2026;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class StubParser(ParsePacket parse) : IFormatParser
{
    public ushort PacketFormat => 2026;

    public int HeaderSizeBytes => PacketHeader.SizeBytes;

    public ulong ReadSessionId(ReadOnlySpan<byte> packet) => PacketHeader.Read(packet).SessionUid;

    public ReadOnlySpan<Range> FindIdentityRanges(ReadOnlySpan<byte> packet) => [];

    public SessionUpdate? Parse(ReadOnlySpan<byte> packet, ReportReadFailure report) => parse(report);
}
