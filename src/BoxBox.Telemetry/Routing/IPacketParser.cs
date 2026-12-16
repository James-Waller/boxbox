using BoxBox.Domain;

namespace BoxBox.Telemetry.Routing;

internal interface IPacketParser
{
    ushort PacketFormat { get; }

    int HeaderSizeBytes { get; }

    SessionUpdate? Parse(ReadOnlySpan<byte> packet, ReportReadFailure report);
}
