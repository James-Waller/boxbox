using BoxBox.Domain;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Formats.Format2026;

internal sealed class Format2026Parser : IPacketParser
{
    public const ushort Format = 2026;

    public ushort PacketFormat => Format;

    public int HeaderSizeBytes => PacketHeader.SizeBytes;

    public SessionUpdate? Parse(ReadOnlySpan<byte> packet, ReportReadFailure report)
    {
        PacketHeader header = PacketHeader.Read(packet);
        PacketId packetId = (PacketId)header.PacketId;

        int? expectedSizeBytes = packetId switch
        {
            PacketId.LapData => PacketLapData.SizeBytes,
            PacketId.Participants => PacketParticipantsData.SizeBytes,
            _ => null,
        };

        if (expectedSizeBytes is null)
        {
            return null;
        }

        if (packet.Length != expectedSizeBytes)
        {
            report(new(ReadFailure.WrongSize) { PacketFormat = Format, PacketId = header.PacketId, PacketSizeBytes = packet.Length });
            return null;
        }

        return packetId switch
        {
            PacketId.LapData => LapDataParser.Parse(packet, report),
            PacketId.Participants => ParticipantsParser.Parse(packet, report),
            _ => null,
        };
    }
}
