using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Formats.Format2026;

internal abstract class PacketParser<TPacket> : IPacketParser
    where TPacket : unmanaged
{
    public abstract PacketId PacketId { get; }

    public int SizeBytes => Unsafe.SizeOf<TPacket>();

    public SessionUpdate Parse(ReadOnlySpan<byte> packet, ReportReadFailure report) =>
        Parse(MemoryMarshal.Read<TPacket>(packet), report);

    protected abstract SessionUpdate Parse(in TPacket packet, ReportReadFailure report);
}
