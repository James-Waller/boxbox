using System.Buffers.Binary;
using System.Text;

namespace BoxBox.Telemetry.Testing;

public static class SpecPacketBuilder
{
    public const int HeaderSizeBytesFromSpecFieldTable =
        sizeof(ushort) + (5 * sizeof(byte)) + sizeof(ulong) + sizeof(float) + (2 * sizeof(uint)) + (2 * sizeof(byte));

    public const int MaxCarsFromSpecConstants = 24;

    public const int MaxParticipantNameBytesFromSpecConstants = 32;

    public const int LiveryColoursFromSpecFieldTable = 4;

    public const int LapDataSizeBytesFromSpecFieldTable =
        (2 * sizeof(uint)) + (4 * (sizeof(ushort) + sizeof(byte))) + (3 * sizeof(float)) + (15 * sizeof(byte))
        + (2 * sizeof(ushort)) + sizeof(byte) + sizeof(float) + sizeof(byte);

    public const int LiveryColourSizeBytesFromSpecFieldTable = 3 * sizeof(byte);

    public const int ParticipantDataSizeBytesFromSpecFieldTable =
        sizeof(byte) + (3 * sizeof(ushort)) + (3 * sizeof(byte)) + MaxParticipantNameBytesFromSpecConstants + (2 * sizeof(byte))
        + sizeof(ushort) + (2 * sizeof(byte)) + (LiveryColoursFromSpecFieldTable * LiveryColourSizeBytesFromSpecFieldTable);

    public const int LobbyInfoDataSizeBytesFromSpecFieldTable =
        sizeof(byte) + sizeof(ushort) + (2 * sizeof(byte)) + MaxParticipantNameBytesFromSpecConstants + (3 * sizeof(byte)) + sizeof(ushort) + sizeof(byte);

    public const byte LapDataPacketId = 2;

    public const byte ParticipantsPacketId = 4;

    public const byte LobbyInfoPacketId = 9;

    public const int LapDataPacketSizeBytesFromSpecPacketTable = 1399;

    public const int ParticipantsPacketSizeBytesFromSpecPacketTable = 1470;

    public const int LobbyInfoPacketSizeBytesFromSpecPacketTable = 1062;

    public static byte[] BuildHeader(HeaderFields header) => BuildPacket(header, HeaderSizeBytesFromSpecFieldTable);

    public static byte[] BuildPacket(HeaderFields header, int packetSizeBytes)
    {
        ArgumentNullException.ThrowIfNull(header);

        byte[] packet = new byte[packetSizeBytes];
        int headerEnd = WriteHeader(packet, header);

        for (int index = headerEnd; index < packet.Length; index++)
        {
            packet[index] = (byte)(index + header.FrameIdentifier);
        }

        return packet;
    }

    public static byte[] BuildLapData(HeaderFields header, IReadOnlyList<LapDataFields> cars, byte timeTrialPbCarIdx = 255, byte timeTrialRivalCarIdx = 255)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(cars);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cars.Count, MaxCarsFromSpecConstants);

        int lapDataEnd = HeaderSizeBytesFromSpecFieldTable + (MaxCarsFromSpecConstants * LapDataSizeBytesFromSpecFieldTable);
        byte[] packet = new byte[lapDataEnd + (2 * sizeof(byte))];
        WriteHeader(packet, header with { PacketId = LapDataPacketId });

        for (int carIndex = 0; carIndex < cars.Count; carIndex++)
        {
            WriteLapData(packet.AsSpan(HeaderSizeBytesFromSpecFieldTable + (carIndex * LapDataSizeBytesFromSpecFieldTable)), cars[carIndex]);
        }

        packet[lapDataEnd] = timeTrialPbCarIdx;
        packet[lapDataEnd + 1] = timeTrialRivalCarIdx;

        return packet;
    }

    public static byte[] BuildParticipants(HeaderFields header, byte numActiveCars, IReadOnlyList<ParticipantFields> participants)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(participants);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(participants.Count, MaxCarsFromSpecConstants);

        int participantsStart = HeaderSizeBytesFromSpecFieldTable + sizeof(byte);
        byte[] packet = new byte[participantsStart + (MaxCarsFromSpecConstants * ParticipantDataSizeBytesFromSpecFieldTable)];
        WriteHeader(packet, header with { PacketId = ParticipantsPacketId });
        packet[HeaderSizeBytesFromSpecFieldTable] = numActiveCars;

        for (int carIndex = 0; carIndex < participants.Count; carIndex++)
        {
            WriteParticipant(packet.AsSpan(participantsStart + (carIndex * ParticipantDataSizeBytesFromSpecFieldTable)), participants[carIndex]);
        }

        return packet;
    }

    public static byte[] BuildLobbyInfo(HeaderFields header, byte numPlayers, IReadOnlyList<LobbyPlayerFields> players)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(players);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(players.Count, MaxCarsFromSpecConstants);

        int playersStart = HeaderSizeBytesFromSpecFieldTable + sizeof(byte);
        byte[] packet = new byte[playersStart + (MaxCarsFromSpecConstants * LobbyInfoDataSizeBytesFromSpecFieldTable)];
        WriteHeader(packet, header with { PacketId = LobbyInfoPacketId });
        packet[HeaderSizeBytesFromSpecFieldTable] = numPlayers;

        for (int playerIndex = 0; playerIndex < players.Count; playerIndex++)
        {
            WriteLobbyPlayer(packet.AsSpan(playersStart + (playerIndex * LobbyInfoDataSizeBytesFromSpecFieldTable)), players[playerIndex]);
        }

        return packet;
    }

    public static int WriteHeader(Span<byte> destination, HeaderFields header)
    {
        ArgumentNullException.ThrowIfNull(header);

        SpecFieldWriter writer = new(destination);
        writer.WriteUInt16(header.PacketFormat);
        writer.WriteUInt8(header.GameYear);
        writer.WriteUInt8(header.GameMajorVersion);
        writer.WriteUInt8(header.GameMinorVersion);
        writer.WriteUInt8(header.PacketVersion);
        writer.WriteUInt8(header.PacketId);
        writer.WriteUInt64(header.SessionUid);
        writer.WriteFloat(header.SessionTime);
        writer.WriteUInt32(header.FrameIdentifier);
        writer.WriteUInt32(header.OverallFrameIdentifier);
        writer.WriteUInt8(header.PlayerCarIndex);
        writer.WriteUInt8(header.SecondaryPlayerCarIndex);

        return writer.Offset;
    }

    private static void WriteLapData(Span<byte> destination, LapDataFields car)
    {
        SpecFieldWriter writer = new(destination);
        writer.WriteUInt32(car.LastLapTimeInMs);
        writer.WriteUInt32(car.CurrentLapTimeInMs);
        writer.WriteUInt16(car.Sector1TimeMsPart);
        writer.WriteUInt8(car.Sector1TimeMinutesPart);
        writer.WriteUInt16(car.Sector2TimeMsPart);
        writer.WriteUInt8(car.Sector2TimeMinutesPart);
        writer.WriteUInt16(car.DeltaToCarInFrontMsPart);
        writer.WriteUInt8(car.DeltaToCarInFrontMinutesPart);
        writer.WriteUInt16(car.DeltaToRaceLeaderMsPart);
        writer.WriteUInt8(car.DeltaToRaceLeaderMinutesPart);
        writer.WriteFloat(car.LapDistance);
        writer.WriteFloat(car.TotalDistance);
        writer.WriteFloat(car.SafetyCarDelta);
        writer.WriteUInt8(car.CarPosition);
        writer.WriteUInt8(car.CurrentLapNum);
        writer.WriteUInt8(car.PitStatus);
        writer.WriteUInt8(car.NumPitStops);
        writer.WriteUInt8(car.Sector);
        writer.WriteUInt8(car.CurrentLapInvalid);
        writer.WriteUInt8(car.Penalties);
        writer.WriteUInt8(car.TotalWarnings);
        writer.WriteUInt8(car.CornerCuttingWarnings);
        writer.WriteUInt8(car.NumUnservedDriveThroughPens);
        writer.WriteUInt8(car.NumUnservedStopGoPens);
        writer.WriteUInt8(car.GridPosition);
        writer.WriteUInt8(car.DriverStatus);
        writer.WriteUInt8(car.ResultStatus);
        writer.WriteUInt8(car.PitLaneTimerActive);
        writer.WriteUInt16(car.PitLaneTimeInLaneInMs);
        writer.WriteUInt16(car.PitStopTimerInMs);
        writer.WriteUInt8(car.PitStopShouldServePen);
        writer.WriteFloat(car.SpeedTrapFastestSpeed);
        writer.WriteUInt8(car.SpeedTrapFastestLap);
    }

    private static void WriteParticipant(Span<byte> destination, ParticipantFields participant)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(participant.LiveryColours.Count, LiveryColoursFromSpecFieldTable);

        SpecFieldWriter writer = new(destination);
        writer.WriteUInt8(participant.AiControlled);
        writer.WriteUInt16(participant.DriverId);
        writer.WriteUInt16(participant.NetworkId);
        writer.WriteUInt16(participant.TeamId);
        writer.WriteUInt8(participant.MyTeam);
        writer.WriteUInt8(participant.RaceNumber);
        writer.WriteUInt8(participant.Nationality);
        writer.WriteText(participant.Name, MaxParticipantNameBytesFromSpecConstants);
        writer.WriteUInt8(participant.YourTelemetry);
        writer.WriteUInt8(participant.ShowOnlineNames);
        writer.WriteUInt16(participant.TechLevel);
        writer.WriteUInt8(participant.Platform);
        writer.WriteUInt8(participant.NumColours);

        foreach (LiveryColourFields colour in participant.LiveryColours)
        {
            writer.WriteUInt8(colour.Red);
            writer.WriteUInt8(colour.Green);
            writer.WriteUInt8(colour.Blue);
        }
    }

    private static void WriteLobbyPlayer(Span<byte> destination, LobbyPlayerFields player)
    {
        SpecFieldWriter writer = new(destination);
        writer.WriteUInt8(player.AiControlled);
        writer.WriteUInt16(player.TeamId);
        writer.WriteUInt8(player.Nationality);
        writer.WriteUInt8(player.Platform);
        writer.WriteText(player.Name, MaxParticipantNameBytesFromSpecConstants);
        writer.WriteUInt8(player.CarNumber);
        writer.WriteUInt8(player.YourTelemetry);
        writer.WriteUInt8(player.ShowOnlineNames);
        writer.WriteUInt16(player.TechLevel);
        writer.WriteUInt8(player.ReadyStatus);
    }

    private ref struct SpecFieldWriter(Span<byte> destination)
    {
        private readonly Span<byte> _destination = destination;

        public int Offset { get; private set; }

        public void WriteUInt8(byte value) => _destination[Offset++] = value;

        public void WriteUInt16(ushort value)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(_destination[Offset..], value);
            Offset += sizeof(ushort);
        }

        public void WriteUInt32(uint value)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(_destination[Offset..], value);
            Offset += sizeof(uint);
        }

        public void WriteUInt64(ulong value)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(_destination[Offset..], value);
            Offset += sizeof(ulong);
        }

        public void WriteFloat(float value)
        {
            BinaryPrimitives.WriteSingleLittleEndian(_destination[Offset..], value);
            Offset += sizeof(float);
        }

        public void WriteText(string text, int sizeBytes)
        {
            Span<byte> field = _destination.Slice(Offset, sizeBytes);
            int written = Encoding.UTF8.GetBytes(text, field);
            field[written..].Clear();
            Offset += sizeBytes;
        }
    }
}
