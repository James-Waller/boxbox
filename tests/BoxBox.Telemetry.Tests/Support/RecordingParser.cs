using System.Collections.Concurrent;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Formats.Format2026;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class RecordingParser(ushort packetFormat = 2026) : IFormatParser, IDisposable
{
    private readonly ConcurrentQueue<byte[]> _packets = new();

    private readonly ManualResetEventSlim _gate = new(initialState: true);

    public ushort PacketFormat => packetFormat;

    public int HeaderSizeBytes => PacketHeader.SizeBytes;

    public ulong ReadSessionId(ReadOnlySpan<byte> packet) => PacketHeader.Read(packet).SessionUid;

    public ReadOnlySpan<Range> FindIdentityRanges(ReadOnlySpan<byte> packet) => [];

    public IReadOnlyList<byte[]> Packets => [.. _packets];

    public void Hold() => _gate.Reset();

    public void Release() => _gate.Set();

    public SessionUpdate? Parse(ReadOnlySpan<byte> packet, ReportReadFailure report)
    {
        _packets.Enqueue(packet.ToArray());
        _gate.Wait();
        return new RecordedUpdate(_packets.Count);
    }

    public void Dispose()
    {
        _gate.Set();
        _gate.Dispose();
    }
}
