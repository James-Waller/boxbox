using System.Buffers.Binary;
using System.Collections.Frozen;
using System.Diagnostics;
using System.Threading.Channels;
using BoxBox.Telemetry.Counting;
using BoxBox.Telemetry.Receiving;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Recording;

internal sealed class SessionRecorder : IAsyncDisposable
{
    private static readonly TimeSpan s_flushInterval = TimeSpan.FromSeconds(2);

    private static readonly Range[] s_everythingAfterThePacketFormat = [new Range(sizeof(ushort), Index.End)];

    private readonly ChannelReader<ReceivedPacket> _packets;

    private readonly OpenRecording _openRecording;

    private readonly FrozenDictionary<ushort, IFormatParser> _parsersByFormat;

    private readonly PacketCounters _counters;

    private readonly CancellationTokenSource _stopSource = new();

    private Task _completion = Task.CompletedTask;

    private long _sessionNumber;

    private RecordingWriter? _writer;

    private long _recordingStartTimestamp;

    private long _lastFlushTimestamp;

    private bool _hasUnflushedPackets;

    public SessionRecorder(ChannelReader<ReceivedPacket> packets, OpenRecording openRecording, IEnumerable<IFormatParser> parsers, PacketCounters counters)
    {
        _packets = packets;
        _openRecording = openRecording;
        _parsersByFormat = parsers.ToFrozenDictionary(parser => parser.PacketFormat);
        _counters = counters;
    }

    public void Start() => _completion = Task.Run(RecordAsync);

    public async ValueTask DisposeAsync()
    {
        await _stopSource.CancelAsync();
        await _completion;
        _stopSource.Dispose();
    }

    private async Task RecordAsync()
    {
        try
        {
            while (await WaitForPacketsAsync(_stopSource.Token))
            {
                RecordQueuedPackets();
            }
        }
        catch (OperationCanceledException) when (_stopSource.IsCancellationRequested)
        {
        }

        RecordQueuedPackets();
        CloseRecording();
    }

    private async ValueTask<bool> WaitForPacketsAsync(CancellationToken stoppingToken)
    {
        if (!_hasUnflushedPackets)
        {
            return await _packets.WaitToReadAsync(stoppingToken);
        }

        TimeSpan untilFlushDue = s_flushInterval - Stopwatch.GetElapsedTime(_lastFlushTimestamp);

        if (untilFlushDue <= TimeSpan.Zero)
        {
            Flush();
            return true;
        }

        using CancellationTokenSource flushDueSource = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        flushDueSource.CancelAfter(untilFlushDue);

        try
        {
            return await _packets.WaitToReadAsync(flushDueSource.Token);
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            Flush();
            return true;
        }
    }

    private void RecordQueuedPackets()
    {
        while (_packets.TryRead(out ReceivedPacket packet))
        {
            Record(packet);
        }
    }

    private void Record(in ReceivedPacket packet)
    {
        if (packet.Session.Number == 0)
        {
            return;
        }

        if (packet.Session.Number != _sessionNumber)
        {
            StartRecording(packet);
        }

        if (_writer is null)
        {
            _counters.IncrementRecordingFailedCount();
            return;
        }

        try
        {
            _writer.Write(Stopwatch.GetElapsedTime(_recordingStartTimestamp, packet.StopwatchTimestamp), packet.Data.Span, FindIdentityRanges(packet.Data.Span));
            _hasUnflushedPackets = true;
        }
        catch (IOException)
        {
            _counters.IncrementRecordingFailedCount();
            CloseRecording();
            return;
        }

        if (Stopwatch.GetElapsedTime(_lastFlushTimestamp) >= s_flushInterval)
        {
            Flush();
        }
    }

    private void StartRecording(in ReceivedPacket packet)
    {
        CloseRecording();
        _sessionNumber = packet.Session.Number;
        _recordingStartTimestamp = packet.StopwatchTimestamp;
        _lastFlushTimestamp = Stopwatch.GetTimestamp();

        try
        {
            _writer = new RecordingWriter(_openRecording(), Guid.NewGuid());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _writer = null;
        }
    }

    private ReadOnlySpan<Range> FindIdentityRanges(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < sizeof(ushort))
        {
            return [];
        }

        if (!_parsersByFormat.TryGetValue(BinaryPrimitives.ReadUInt16LittleEndian(packet), out IFormatParser? parser))
        {
            return s_everythingAfterThePacketFormat;
        }

        return packet.Length < parser.HeaderSizeBytes ? [] : parser.FindIdentityRanges(packet);
    }

    private void Flush()
    {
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
