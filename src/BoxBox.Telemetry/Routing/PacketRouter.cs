using System.Buffers.Binary;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Counting;
using BoxBox.Telemetry.Receiving;

namespace BoxBox.Telemetry.Routing;

internal sealed class PacketRouter
{
    private readonly Dictionary<ushort, IFormatParser> _parsersByFormat;

    private readonly PacketCounters _counters;

    private readonly ReportReadFailure _report;

    public PacketRouter(IEnumerable<IFormatParser> parsers, PacketCounters counters, ReportReadFailure report)
    {
        _parsersByFormat = parsers.ToDictionary(parser => parser.PacketFormat);
        _counters = counters;
        _report = report;
    }

    public async IAsyncEnumerable<SessionUpdate> RouteAllAsync(IAsyncEnumerable<ReceivedPacket> packets)
    {
        long sessionNumber = 0;

        await foreach (ReceivedPacket packet in packets)
        {
            if (packet.Session.Number != sessionNumber)
            {
                sessionNumber = packet.Session.Number;
                yield return new SessionStartedUpdate(packet.Session.SessionId);
            }

            if (Route(packet.Data.Span) is SessionUpdate update)
            {
                yield return update;
            }
        }
    }

    public SessionUpdate? Route(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < sizeof(ushort))
        {
            Fail(new(ReadFailure.TooShort) { PacketSizeBytes = packet.Length });
            return null;
        }

        ushort packetFormat = BinaryPrimitives.ReadUInt16LittleEndian(packet);

        if (!_parsersByFormat.TryGetValue(packetFormat, out IFormatParser? parser))
        {
            Fail(new(ReadFailure.UnsupportedFormat) { PacketFormat = packetFormat });
            return null;
        }

        if (packet.Length < parser.HeaderSizeBytes)
        {
            Fail(new(ReadFailure.TooShort) { PacketFormat = packetFormat, PacketSizeBytes = packet.Length });
            return null;
        }

        SessionUpdate? update;

        try
        {
            update = parser.Parse(packet, Fail);
        }
        catch (Exception exception)
        {
            Fail(new(ReadFailure.ParserError) { PacketFormat = packetFormat, Error = exception });
            return null;
        }

        if (update is not null)
        {
            _counters.IncrementParsedCount();
        }

        return update;
    }

    private void Fail(ReadFailedEventArgs failure)
    {
        _counters.IncrementFailureCount(failure.Failure);
        _report(failure);
    }
}
