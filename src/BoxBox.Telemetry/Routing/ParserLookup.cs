using System.Buffers.Binary;
using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;

namespace BoxBox.Telemetry.Routing;

internal sealed class ParserLookup(IEnumerable<IFormatParser> parsers)
{
    private readonly FrozenDictionary<ushort, IFormatParser> _parsersByFormat = parsers.ToFrozenDictionary(parser => parser.PacketFormat);

    public static ushort? ReadPacketFormat(ReadOnlySpan<byte> packet) =>
        packet.Length >= sizeof(ushort) ? BinaryPrimitives.ReadUInt16LittleEndian(packet) : null;

    public bool TryFindParser(ReadOnlySpan<byte> packet, [NotNullWhen(true)] out IFormatParser? parser, [NotNullWhen(false)] out ReadFailure? failure)
    {
        parser = null;

        if (ReadPacketFormat(packet) is not ushort packetFormat)
        {
            failure = ReadFailure.TooShort;
            return false;
        }

        if (!_parsersByFormat.TryGetValue(packetFormat, out IFormatParser? found))
        {
            failure = ReadFailure.UnsupportedFormat;
            return false;
        }

        if (packet.Length < found.HeaderSizeBytes)
        {
            failure = ReadFailure.TooShort;
            return false;
        }

        parser = found;
        failure = null;
        return true;
    }
}
