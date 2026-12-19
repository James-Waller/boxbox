using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Recording;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly struct IdentityPatchHeader(uint packetOrdinal, int offset, int identitySizeBytes)
{
    public readonly uint PacketOrdinal = packetOrdinal;
    public readonly ushort Offset = checked((ushort)offset);
    public readonly ushort IdentitySizeBytes = checked((ushort)identitySizeBytes);

    public static int SizeBytes => Unsafe.SizeOf<IdentityPatchHeader>();
}
