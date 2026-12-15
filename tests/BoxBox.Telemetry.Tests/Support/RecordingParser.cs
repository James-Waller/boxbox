using System.Collections.Concurrent;
using BoxBox.Telemetry.Formats.Format2026;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class RecordingParser(ushort packetFormat = 2026) : IPacketParser, IDisposable
{
    private readonly ConcurrentQueue<byte[]> _packets = new();

    private readonly ManualResetEventSlim _gate = new(initialState: true);

    public ushort PacketFormat => packetFormat;

    public int HeaderSizeBytes => PacketHeader.SizeBytes;

    public IReadOnlyList<byte[]> Packets => [.. _packets];

    public void Hold() => _gate.Reset();

    public void Release() => _gate.Set();

    public void Parse(ReadOnlySpan<byte> packet)
    {
        _packets.Enqueue(packet.ToArray());
        _gate.Wait();
    }

    public void Dispose()
    {
        _gate.Set();
        _gate.Dispose();
    }
}
