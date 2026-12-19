using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Recording;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly struct PacketRecordHeader(TimeSpan elapsed, int packetSizeBytes)
{
    public readonly long ElapsedTicks = elapsed.Ticks;
    public readonly ushort PacketSizeBytes = checked((ushort)packetSizeBytes);

    public static int SizeBytes => Unsafe.SizeOf<PacketRecordHeader>();

    public TimeSpan Elapsed => TimeSpan.FromTicks(ElapsedTicks);
}
