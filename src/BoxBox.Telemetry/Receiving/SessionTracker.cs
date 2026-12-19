using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Receiving;

internal sealed class SessionTracker(ParserLookup parsers)
{
    private SessionStamp _current;

    public SessionStamp Stamp(ReadOnlySpan<byte> packet)
    {
        if (!parsers.TryFindParser(packet, out IFormatParser? parser, out _))
        {
            return _current;
        }

        ulong sessionId = parser.ReadSessionId(packet);

        if (_current.Number == 0 || sessionId != _current.SessionId)
        {
            _current = new(_current.Number + 1, sessionId);
        }

        return _current;
    }
}
