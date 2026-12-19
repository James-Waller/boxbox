using BoxBox.Domain.Changes;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Receiving;

namespace BoxBox.Telemetry.Routing;

internal sealed class PacketRouter(ParserLookup parsers, ReportReadFailure report)
{
    private long _parsedCount;

    private long _tooShortCount;

    private long _unsupportedFormatCount;

    private long _wrongSizeCount;

    private long _unknownValueCount;

    private long _parserErrorCount;

    public long ParsedCount => Interlocked.Read(ref _parsedCount);

    public long GetFailureCount(ReadFailure failure) => Interlocked.Read(ref FindFailureCount(failure));

    public async IAsyncEnumerable<SessionChange> RouteAllAsync(IAsyncEnumerable<ReceivedPacket> packets)
    {
        long sessionNumber = 0;

        await foreach (ReceivedPacket packet in packets)
        {
            if (packet.SessionStamp.Number != sessionNumber)
            {
                sessionNumber = packet.SessionStamp.Number;
                yield return new SessionStart(packet.SessionStamp.SessionId);
            }

            if (Route(packet.Data.Span) is SessionUpdate update)
            {
                yield return update;
            }
        }
    }

    public SessionUpdate? Route(ReadOnlySpan<byte> packet)
    {
        if (!parsers.TryFindParser(packet, out IFormatParser? parser, out ReadFailure? failure))
        {
            Fail(new(failure.Value)
            {
                PacketFormat = ParserLookup.ReadPacketFormat(packet),
                PacketSizeBytes = failure == ReadFailure.TooShort ? packet.Length : null,
            });
            return null;
        }

        SessionUpdate? update;

        try
        {
            update = parser.Parse(packet, Fail);
        }
        catch (Exception exception)
        {
            Fail(new(ReadFailure.ParserError) { PacketFormat = parser.PacketFormat, Error = exception });
            return null;
        }

        if (update is not null)
        {
            Interlocked.Increment(ref _parsedCount);
        }

        return update;
    }

    private void Fail(ReadFailedEventArgs failure)
    {
        Interlocked.Increment(ref FindFailureCount(failure.Failure));
        report(failure);
    }

    private ref long FindFailureCount(ReadFailure failure)
    {
        switch (failure)
        {
            case ReadFailure.TooShort:
                return ref _tooShortCount;
            case ReadFailure.UnsupportedFormat:
                return ref _unsupportedFormatCount;
            case ReadFailure.WrongSize:
                return ref _wrongSizeCount;
            case ReadFailure.UnknownValue:
                return ref _unknownValueCount;
            case ReadFailure.ParserError:
                return ref _parserErrorCount;
            default:
                throw new ArgumentOutOfRangeException(nameof(failure), failure, null);
        }
    }
}
