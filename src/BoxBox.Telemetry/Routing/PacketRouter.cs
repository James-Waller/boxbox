using System.Buffers.Binary;
using BoxBox.Telemetry.Counting;

namespace BoxBox.Telemetry.Routing;

internal sealed class PacketRouter(IEnumerable<IPacketParser> parsers, PacketCounters counters)
{
    private readonly Dictionary<ushort, IPacketParser> _parsersByFormat =
        parsers.ToDictionary(parser => parser.PacketFormat);

    public void Route(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < sizeof(ushort))
        {
            counters.IncrementTooShortCount();
            return;
        }

        ushort packetFormat = BinaryPrimitives.ReadUInt16LittleEndian(packet);

        if (!_parsersByFormat.TryGetValue(packetFormat, out IPacketParser? parser))
        {
            counters.IncrementUnsupportedFormatCount();
            return;
        }

        if (packet.Length < parser.HeaderSizeBytes)
        {
            counters.IncrementTooShortCount();
            return;
        }

        parser.Parse(packet);
        counters.IncrementParsedCount();
    }
}
