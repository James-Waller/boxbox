using System.Buffers.Binary;
using BoxBox.Domain;
using BoxBox.Telemetry.Counting;

namespace BoxBox.Telemetry.Routing;

internal sealed class PacketRouter
{
    private readonly Dictionary<ushort, IPacketParser> _parsersByFormat;

    private readonly PacketCounters _counters;

    private readonly ReportReadFailure _report;

    private readonly ReportReadFailure _reportDuringParse;

    private bool _isPacketLost;

    public PacketRouter(IEnumerable<IPacketParser> parsers, PacketCounters counters, ReportReadFailure report)
    {
        _parsersByFormat = parsers.ToDictionary(parser => parser.PacketFormat);
        _counters = counters;
        _report = report;
        _reportDuringParse = ReportDuringParse;
    }

    public SessionUpdate? Route(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < sizeof(ushort))
        {
            Fail(new(ReadFailure.TooShort) { PacketSizeBytes = packet.Length });
            return null;
        }

        ushort packetFormat = BinaryPrimitives.ReadUInt16LittleEndian(packet);

        if (!_parsersByFormat.TryGetValue(packetFormat, out IPacketParser? parser))
        {
            Fail(new(ReadFailure.UnsupportedFormat) { PacketFormat = packetFormat });
            return null;
        }

        if (packet.Length < parser.HeaderSizeBytes)
        {
            Fail(new(ReadFailure.TooShort) { PacketFormat = packetFormat, PacketSizeBytes = packet.Length });
            return null;
        }

        _isPacketLost = false;
        SessionUpdate? update;

        try
        {
            update = parser.Parse(packet, _reportDuringParse);
        }
        catch (Exception exception)
        {
            Fail(new(ReadFailure.ParserError) { PacketFormat = packetFormat, Error = exception });
            return null;
        }

        if (_isPacketLost)
        {
            return null;
        }

        _counters.IncrementParsedCount();
        return update;
    }

    private void ReportDuringParse(ReadFailedEventArgs failure)
    {
        _isPacketLost |= failure.Failure != ReadFailure.UnknownValue;
        Fail(failure);
    }

    private void Fail(ReadFailedEventArgs failure)
    {
        _counters.IncrementFailureCount(failure.Failure);
        _report(failure);
    }
}
