using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly struct PacketLobbyInfoData
{
    public readonly PacketHeader Header;
    public readonly byte NumPlayers;
    public readonly CarArray<LobbyInfoData> LobbyPlayers;
}
