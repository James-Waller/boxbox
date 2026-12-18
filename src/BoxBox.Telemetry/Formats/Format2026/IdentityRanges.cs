using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Formats.Format2026;

internal static class IdentityRanges
{
    private static readonly Range[] s_participantNames =
        FindNames<PacketParticipantsData, ParticipantData>(nameof(PacketParticipantsData.Participants), nameof(ParticipantData.Name));

    private static readonly Range[] s_lobbyPlayerNames =
        FindNames<PacketLobbyInfoData, LobbyInfoData>(nameof(PacketLobbyInfoData.LobbyPlayers), nameof(LobbyInfoData.Name));

    private static readonly Range[] s_everythingAfterTheHeader = [new Range(PacketHeader.SizeBytes, Index.End)];

    public static ReadOnlySpan<Range> Find(ReadOnlySpan<byte> packet) =>
        (PacketId)PacketHeader.Read(packet).PacketId switch
        {
            PacketId.Participants => packet.Length == Unsafe.SizeOf<PacketParticipantsData>() ? s_participantNames : s_everythingAfterTheHeader,
            PacketId.LobbyInfo => packet.Length == Unsafe.SizeOf<PacketLobbyInfoData>() ? s_lobbyPlayerNames : s_everythingAfterTheHeader,
            _ => [],
        };

    private static Range[] FindNames<TPacket, TPlayer>(string playersFieldName, string nameFieldName)
        where TPacket : unmanaged
        where TPlayer : unmanaged
    {
        int playersOffset = (int)Marshal.OffsetOf<TPacket>(playersFieldName);
        int nameOffset = (int)Marshal.OffsetOf<TPlayer>(nameFieldName);
        int playerSizeBytes = Unsafe.SizeOf<TPlayer>();

        return
        [
            .. Enumerable.Range(0, ArrayLengths.Cars)
                .Select(playerIndex => playersOffset + (playerIndex * playerSizeBytes) + nameOffset)
                .Select(nameStart => new Range(nameStart, nameStart + ArrayLengths.ParticipantNameBytes)),
        ];
    }
}
