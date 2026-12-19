using System.Diagnostics;
using System.Runtime.CompilerServices;
using BoxBox.Domain.Changes;
using BoxBox.Telemetry.Formats;
using BoxBox.Telemetry.Receiving;
using BoxBox.Telemetry.Recording;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Replaying;

internal sealed class TelemetryReplay : IDisposable
{
    private readonly RecordingReader _reader;

    private readonly ParserLookup _parsers = new(PacketFormats.CreateSupportedParsers());

    public TelemetryReplay(Stream telemetry, Stream? identity) => _reader = RecordingReader.Open(telemetry, identity);

    public bool HasNames => _reader.HasIdentity;

    public static TelemetryReplay Open(string folder)
    {
        string identityPath = Path.Combine(folder, RecordingFileNames.Identity);
        FileStream telemetry = File.OpenRead(Path.Combine(folder, RecordingFileNames.Telemetry));
        FileStream? identity = null;

        try
        {
            identity = File.Exists(identityPath) ? File.OpenRead(identityPath) : null;
        }
        catch
        {
            telemetry.Dispose();
            throw;
        }

        return new TelemetryReplay(telemetry, identity);
    }

    public async IAsyncEnumerable<ReadOnlyMemory<byte>> ReadPacketsAsync(ReplayPace pace, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (ReceivedPacket packet in ReadPacedAsync(pace, cancellationToken))
        {
            yield return packet.Data;
        }
    }

    public IAsyncEnumerable<SessionChange> ReadChangesAsync(ReplayPace pace, CancellationToken cancellationToken) =>
        new PacketRouter(_parsers, static _ => { }).RouteAllAsync(StampSessionsAsync(ReadPacedAsync(pace, cancellationToken)));

    public void Dispose() => _reader.Dispose();

    private static long ToStopwatchTicks(TimeSpan elapsed) => (long)(elapsed.TotalSeconds * Stopwatch.Frequency);

    private async IAsyncEnumerable<ReceivedPacket> ReadPacedAsync(ReplayPace pace, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        long startTimestamp = Stopwatch.GetTimestamp();

        await foreach (RecordedPacket packet in _reader.ReadPacketsAsync(cancellationToken))
        {
            TimeSpan untilDue = packet.Elapsed - Stopwatch.GetElapsedTime(startTimestamp);

            if (pace == ReplayPace.Recorded && untilDue > TimeSpan.Zero)
            {
                await Task.Delay(untilDue, cancellationToken);
            }

            yield return new ReceivedPacket(packet.Data, startTimestamp + ToStopwatchTicks(packet.Elapsed), SessionStamp: default);
        }
    }

    private async IAsyncEnumerable<ReceivedPacket> StampSessionsAsync(IAsyncEnumerable<ReceivedPacket> packets)
    {
        SessionTracker sessionTracker = new(_parsers);

        await foreach (ReceivedPacket packet in packets)
        {
            yield return packet with { SessionStamp = sessionTracker.Stamp(packet.Data.Span) };
        }
    }
}
