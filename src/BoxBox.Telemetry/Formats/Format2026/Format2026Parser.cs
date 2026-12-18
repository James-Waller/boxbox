using System.Collections.Frozen;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Formats.Format2026;

internal sealed class Format2026Parser : IFormatParser
{
    private static readonly FrozenDictionary<PacketId, IPacketParser> s_parsersById =
        new IPacketParser[] { new LapDataParser(), new ParticipantsParser() }.ToFrozenDictionary(parser => parser.PacketId);

    public ushort PacketFormat => 2026;

    public int HeaderSizeBytes => PacketHeader.SizeBytes;

    public ulong ReadSessionId(ReadOnlySpan<byte> packet) => PacketHeader.Read(packet).SessionUid;

    public ReadOnlySpan<Range> FindIdentityRanges(ReadOnlySpan<byte> packet) => IdentityRanges.Find(packet);

    public SessionUpdate? Parse(ReadOnlySpan<byte> packet, ReportReadFailure report)
    {
        PacketHeader header = PacketHeader.Read(packet);

        if (!s_parsersById.TryGetValue((PacketId)header.PacketId, out IPacketParser? parser))
        {
            return null;
        }

        if (packet.Length != parser.SizeBytes)
        {
            report(new(ReadFailure.WrongSize) { PacketFormat = PacketFormat, PacketId = header.PacketId, PacketSizeBytes = packet.Length });
            return null;
        }

        return parser.Parse(packet, report);
    }
}
