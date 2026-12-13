using System.Buffers.Binary;
using BoxBox.Telemetry.Formats.Format2026;

namespace BoxBox.Telemetry.Routing;

internal sealed class PacketRouter(IEnumerable<IPacketParser> parsers, PacketCounters counters)
{
    private readonly Dictionary<ushort, IPacketParser> _parsersByFormat =
        parsers.ToDictionary(parser => parser.PacketFormat);

    public static IPacketParser[] SupportedFormats() => [new Format2026Parser()];

    public static PacketRouter ForSupportedFormats(PacketCounters counters) => new(SupportedFormats(), counters);

    public void Route(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < sizeof(ushort))
        {
            counters.CountTooShort();
            return;
        }

        ushort packetFormat = BinaryPrimitives.ReadUInt16LittleEndian(packet);

        if (!_parsersByFormat.TryGetValue(packetFormat, out IPacketParser? parser))
        {
            counters.CountUnsupportedFormat();
            return;
        }

        if (packet.Length < parser.HeaderSize)
        {
            counters.CountTooShort();
            return;
        }

        parser.Parse(packet);
        counters.CountParsed();
    }
}
