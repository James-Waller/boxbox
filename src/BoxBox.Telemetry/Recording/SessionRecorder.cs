using System.Diagnostics;
using System.Threading.Channels;
using BoxBox.Telemetry.Listening;
using BoxBox.Telemetry.Receiving;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Recording;

internal sealed class SessionRecorder : IAsyncDisposable
{
    private static readonly TimeSpan s_flushInterval = TimeSpan.FromSeconds(2);

    private static readonly Range[] s_everythingAfterThePacketFormat = [new Range(sizeof(ushort), Index.End)];

    private readonly Channel<ReceivedPacket> _packets;

    private readonly OpenRecording _openRecording;

    private readonly ParserLookup _parsers;

    private readonly TimeSpan _idleTimeout;

    private Task _completion = Task.CompletedTask;

    private long _sessionNumber;

    private RecordingWriter? _writer;

    private long _recordingStartTimestamp;

    private long _lastPacketTimestamp;

    private long _lastFlushTimestamp;

    private bool _hasUnflushedPackets;

    private long _droppedCount;

    private long _failedCount;

    public SessionRecorder(OpenRecording openRecording, ParserLookup parsers, TelemetryListenerSettings settings)
    {
        _packets = Channel.CreateBounded<ReceivedPacket>(
            new BoundedChannelOptions(settings.RecordingBacklogCapacity)
            {
                FullMode = BoundedChannelFullMode.DropWrite,
                SingleReader = true,
                SingleWriter = true,
            },
            _ => Interlocked.Increment(ref _droppedCount));
        _openRecording = openRecording;
        _parsers = parsers;
        _idleTimeout = settings.RecordingIdleTimeout;
    }

    public ChannelWriter<ReceivedPacket> Packets => _packets.Writer;

    public long DroppedCount => Interlocked.Read(ref _droppedCount);

    public long FailedCount => Interlocked.Read(ref _failedCount);

    public void Start() => _completion = Task.Run(RecordAsync);

    public async ValueTask DisposeAsync()
    {
        _packets.Writer.TryComplete();
        await _completion;
    }

    private static TimeSpan TimeLeft(TimeSpan interval, long sinceTimestamp)
    {
        TimeSpan left = interval - Stopwatch.GetElapsedTime(sinceTimestamp);
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    private static TimeSpan Sooner(TimeSpan first, TimeSpan second) =>
        first == Timeout.InfiniteTimeSpan || (second != Timeout.InfiniteTimeSpan && second < first) ? second : first;

    private async Task RecordAsync()
    {
        while (await WaitForPacketsAsync())
        {
            while (_packets.Reader.TryRead(out ReceivedPacket packet))
            {
                Record(packet);
            }

            FlushIfDue();
            CloseIfIdle();
        }

        CloseRecording();
    }

    private async ValueTask<bool> WaitForPacketsAsync()
    {
        using CancellationTokenSource dueSource = new(Sooner(TimeUntilFlushIsDue(), TimeUntilIdle()));

        try
        {
            return await _packets.Reader.WaitToReadAsync(dueSource.Token);
        }
        catch (OperationCanceledException) when (dueSource.IsCancellationRequested)
        {
            return true;
        }
    }

    private TimeSpan TimeUntilFlushIsDue() =>
        _hasUnflushedPackets ? TimeLeft(s_flushInterval, _lastFlushTimestamp) : Timeout.InfiniteTimeSpan;

    private TimeSpan TimeUntilIdle() =>
        _sessionNumber != 0 ? TimeLeft(_idleTimeout, _lastPacketTimestamp) : Timeout.InfiniteTimeSpan;

    private void Record(in ReceivedPacket packet)
    {
        if (packet.SessionStamp.Number == 0)
        {
            return;
        }

        if (packet.SessionStamp.Number != _sessionNumber)
        {
            StartRecording(packet);
        }

        _lastPacketTimestamp = packet.StopwatchTimestamp;
        WriteOrCountFailure(packet);
        FlushIfDue();
    }

    private void StartRecording(in ReceivedPacket packet)
    {
        CloseRecording();
        _sessionNumber = packet.SessionStamp.Number;
        _recordingStartTimestamp = packet.StopwatchTimestamp;
        _lastFlushTimestamp = Stopwatch.GetTimestamp();

        try
        {
            _writer = RecordingWriter.Open(_openRecording(), Guid.NewGuid());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _writer = null;
        }
    }

    private void WriteOrCountFailure(in ReceivedPacket packet)
    {
        if (_writer is null)
        {
            Interlocked.Increment(ref _failedCount);
            return;
        }

        try
        {
            _writer.Write(Stopwatch.GetElapsedTime(_recordingStartTimestamp, packet.StopwatchTimestamp), packet.Data.Span, FindIdentityRanges(packet.Data.Span));
            _hasUnflushedPackets = true;
        }
        catch (IOException)
        {
            Interlocked.Increment(ref _failedCount);
            CloseRecording();
        }
    }

    private ReadOnlySpan<Range> FindIdentityRanges(ReadOnlySpan<byte> packet)
    {
        if (_parsers.TryFindParser(packet, out IFormatParser? parser, out ReadFailure failure))
        {
            return parser.FindIdentityRanges(packet);
        }

        return failure == ReadFailure.UnsupportedFormat ? s_everythingAfterThePacketFormat : [];
    }

    private void FlushIfDue()
    {
        if (TimeUntilFlushIsDue() != TimeSpan.Zero)
        {
            return;
        }

        _lastFlushTimestamp = Stopwatch.GetTimestamp();
        _hasUnflushedPackets = false;

        try
        {
            _writer?.Flush();
        }
        catch (IOException)
        {
            CloseRecording();
        }
    }

    private void CloseIfIdle()
    {
        if (TimeUntilIdle() == TimeSpan.Zero)
        {
            CloseRecording();
            _sessionNumber = 0;
        }
    }

    private void CloseRecording()
    {
        RecordingWriter? writer = _writer;
        _writer = null;
        _hasUnflushedPackets = false;

        try
        {
            writer?.Dispose();
        }
        catch (IOException)
        {
        }
    }
}
