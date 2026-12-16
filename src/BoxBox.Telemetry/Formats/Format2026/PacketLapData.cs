using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly struct PacketLapData
{
    public readonly PacketHeader Header;
    public readonly CarArray<LapData> LapData;
    public readonly byte TimeTrialPbCarIdx;
    public readonly byte TimeTrialRivalCarIdx;

    public static int SizeBytes => Unsafe.SizeOf<PacketLapData>();

    public static PacketLapData Read(ReadOnlySpan<byte> packet) => MemoryMarshal.Read<PacketLapData>(packet);
}
