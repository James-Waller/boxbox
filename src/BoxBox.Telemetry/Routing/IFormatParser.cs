using BoxBox.Domain.Updates;

namespace BoxBox.Telemetry.Routing;

internal interface IFormatParser
{
    ushort PacketFormat { get; }

    int HeaderSizeBytes { get; }

    ulong ReadSessionId(ReadOnlySpan<byte> packet);

    ReadOnlySpan<Range> FindIdentityRanges(ReadOnlySpan<byte> packet);

    SessionUpdate? Parse(ReadOnlySpan<byte> packet, ReportReadFailure report);
}
