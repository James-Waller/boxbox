using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Formats.Format2026;

internal interface IPacketParser
{
    PacketId PacketId { get; }

    int SizeBytes { get; }

    SessionUpdate Parse(ReadOnlySpan<byte> packet, ReportReadFailure report);
}
