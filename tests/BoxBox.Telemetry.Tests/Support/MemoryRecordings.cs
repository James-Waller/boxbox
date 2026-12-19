using System.Collections.Concurrent;
using BoxBox.Telemetry.Recording;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class MemoryRecordings(CreateRecordingStream? createStream = null)
{
    private readonly ConcurrentQueue<(Stream Telemetry, Stream Identity)> _opened = new();

    public int OpenedCount => _opened.Count;

    public int ClosedCount => _opened.Count(streams => !streams.Telemetry.CanWrite && !streams.Identity.CanWrite);

    public RecordingStreams Open()
    {
        Stream telemetry = createStream?.Invoke() ?? new MemoryStream();
        Stream identity = createStream?.Invoke() ?? new MemoryStream();
        _opened.Enqueue((telemetry, identity));
        return new RecordingStreams(telemetry, identity);
    }

    public IReadOnlyList<RecordingFiles> TakeFiles() =>
        [.. _opened.Select(streams => new RecordingFiles(((MemoryStream)streams.Telemetry).ToArray(), ((MemoryStream)streams.Identity).ToArray()))];
}
