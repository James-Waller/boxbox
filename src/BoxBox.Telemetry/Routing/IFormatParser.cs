using BoxBox.Domain.Updates;

namespace BoxBox.Telemetry.Routing;

internal interface IFormatParser
{
    ushort PacketFormat { get; }

    int HeaderSizeBytes { get; }

    SessionUpdate? Parse(ReadOnlySpan<byte> packet, ReportReadFailure report);
}
