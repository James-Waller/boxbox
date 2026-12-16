using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly struct PacketParticipantsData
{
    public readonly PacketHeader Header;
    public readonly byte NumActiveCars;
    public readonly CarArray<ParticipantData> Participants;

    public static int SizeBytes => Unsafe.SizeOf<PacketParticipantsData>();

    public static PacketParticipantsData Read(ReadOnlySpan<byte> packet) => MemoryMarshal.Read<PacketParticipantsData>(packet);
}
