using System.Diagnostics;
using System.Runtime.CompilerServices;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Counting;
using BoxBox.Telemetry.Formats;
using BoxBox.Telemetry.Receiving;
using BoxBox.Telemetry.Recording;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry;

public sealed class TelemetryReplay : IDisposable
{
    private readonly RecordingReader _reader;

    public TelemetryReplay(Stream telemetry, Stream? identity) => _reader = new RecordingReader(telemetry, identity);

    public async IAsyncEnumerable<ReadOnlyMemory<byte>> ReadPacketsAsync(ReplayPace pace, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (RecordedPacket packet in ReadPacedAsync(pace, cancellationToken))
        {
            yield return packet.Data;
        }
    }

    internal async IAsyncEnumerable<SessionUpdate> ReadUpdatesAsync(ReplayPace pace, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        IFormatParser[] parsers = PacketFormats.CreateSupportedParsers();
        PacketRouter router = new(parsers, new PacketCounters(), static _ => { });
        SessionTracker sessions = new(parsers);

        await foreach (SessionUpdate update in router.RouteAllAsync(ReceiveAsync(sessions, pace, cancellationToken)))
        {
            yield return update;
        }
    }

    public void Dispose() => _reader.Dispose();

    private async IAsyncEnumerable<ReceivedPacket> ReceiveAsync(SessionTracker sessions, ReplayPace pace, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (RecordedPacket packet in ReadPacedAsync(pace, cancellationToken))
        {
            yield return new ReceivedPacket(packet.Data, Stopwatch.GetTimestamp(), sessions.Track(packet.Data.Span));
        }
    }

    private async IAsyncEnumerable<RecordedPacket> ReadPacedAsync(ReplayPace pace, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        long startTimestamp = Stopwatch.GetTimestamp();

        await foreach (RecordedPacket packet in _reader.ReadPacketsAsync(cancellationToken))
        {
            TimeSpan untilDue = packet.Elapsed - Stopwatch.GetElapsedTime(startTimestamp);

            if (pace == ReplayPace.Recorded && untilDue > TimeSpan.Zero)
            {
                await Task.Delay(untilDue, cancellationToken);
            }

            yield return packet;
        }
    }
}
