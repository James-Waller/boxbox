using System.Buffers.Binary;
using System.Collections.Frozen;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Receiving;

internal sealed class SessionTracker(IEnumerable<IFormatParser> parsers)
{
    private readonly FrozenDictionary<ushort, IFormatParser> _parsersByFormat = parsers.ToFrozenDictionary(parser => parser.PacketFormat);

    private PacketSession _current;

    public PacketSession Track(ReadOnlySpan<byte> packet)
    {
        if (TryReadSessionId(packet) is ulong sessionId && (_current.Number == 0 || sessionId != _current.SessionId))
        {
            _current = new(_current.Number + 1, sessionId);
        }

        return _current;
    }

    private ulong? TryReadSessionId(ReadOnlySpan<byte> packet) =>
        packet.Length >= sizeof(ushort)
            && _parsersByFormat.TryGetValue(BinaryPrimitives.ReadUInt16LittleEndian(packet), out IFormatParser? parser)
            && packet.Length >= parser.HeaderSizeBytes
                ? parser.ReadSessionId(packet)
                : null;
}
