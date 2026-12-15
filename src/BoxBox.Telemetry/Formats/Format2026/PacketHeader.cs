using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly struct PacketHeader
{
    public readonly ushort PacketFormat;
    public readonly byte GameYear;
    public readonly byte GameMajorVersion;
    public readonly byte GameMinorVersion;
    public readonly byte PacketVersion;
    public readonly byte PacketId;
    public readonly ulong SessionUid;
    public readonly float SessionTime;
    public readonly uint FrameIdentifier;
    public readonly uint OverallFrameIdentifier;
    public readonly byte PlayerCarIndex;
    public readonly byte SecondaryPlayerCarIndex;

    public static int SizeBytes => Unsafe.SizeOf<PacketHeader>();

    public static PacketHeader Read(ReadOnlySpan<byte> packet) => MemoryMarshal.Read<PacketHeader>(packet);
}
