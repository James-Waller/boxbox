using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BoxBox.Telemetry.Formats.Format2026;
using BoxBox.Telemetry.Testing;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class PacketLayoutTests
{
    private const int CarIndex = 5;

    [Fact]
    public void LapDataSizesMatchSpec()
    {
        Assert.Equal(SpecPacketBuilder.LapDataSizeBytesFromSpecFieldTable, Unsafe.SizeOf<LapData>());
        Assert.Equal(SpecPacketBuilder.LapDataPacketSizeBytesFromSpecPacketTable, Unsafe.SizeOf<PacketLapData>());
        Assert.Equal(SpecPacketBuilder.LapDataPacketSizeBytesFromSpecPacketTable, SpecPacketBuilder.BuildLapData(new(), []).Length);
    }

    [Fact]
    public void ParticipantsSizesMatchSpec()
    {
        Assert.Equal(SpecPacketBuilder.LiveryColourSizeBytesFromSpecFieldTable, Unsafe.SizeOf<LiveryColour>());
        Assert.Equal(SpecPacketBuilder.ParticipantDataSizeBytesFromSpecFieldTable, Unsafe.SizeOf<ParticipantData>());
        Assert.Equal(SpecPacketBuilder.ParticipantsPacketSizeBytesFromSpecPacketTable, Unsafe.SizeOf<PacketParticipantsData>());
        Assert.Equal(SpecPacketBuilder.ParticipantsPacketSizeBytesFromSpecPacketTable, SpecPacketBuilder.BuildParticipants(new(), 0, []).Length);
    }

    [Fact]
    public void LobbyInfoSizesMatchSpec()
    {
        Assert.Equal(SpecPacketBuilder.LobbyInfoDataSizeBytesFromSpecFieldTable, Unsafe.SizeOf<LobbyInfoData>());
        Assert.Equal(SpecPacketBuilder.LobbyInfoPacketSizeBytesFromSpecPacketTable, Unsafe.SizeOf<PacketLobbyInfoData>());
        Assert.Equal(SpecPacketBuilder.LobbyInfoPacketSizeBytesFromSpecPacketTable, SpecPacketBuilder.BuildLobbyInfo(new(), 0, []).Length);
    }

    [Fact]
    public void LapDataReadTakesEveryFieldFromItsSpecPosition()
    {
        LapDataFields written = new()
        {
            LastLapTimeInMs = 0x0403_0201,
            CurrentLapTimeInMs = 0x0807_0605,
            Sector1TimeMsPart = 0x0A09,
            Sector1TimeMinutesPart = 0x0B,
            Sector2TimeMsPart = 0x0D0C,
            Sector2TimeMinutesPart = 0x0E,
            DeltaToCarInFrontMsPart = 0x100F,
            DeltaToCarInFrontMinutesPart = 0x11,
            DeltaToRaceLeaderMsPart = 0x1312,
            DeltaToRaceLeaderMinutesPart = 0x14,
            LapDistance = 1234.5f,
            TotalDistance = 5678.25f,
            SafetyCarDelta = -1.5f,
            CarPosition = 0x15,
            CurrentLapNum = 0x16,
            PitStatus = 0x17,
            NumPitStops = 0x18,
            Sector = 0x19,
            CurrentLapInvalid = 0x1A,
            Penalties = 0x1B,
            TotalWarnings = 0x1C,
            CornerCuttingWarnings = 0x1D,
            NumUnservedDriveThroughPens = 0x1E,
            NumUnservedStopGoPens = 0x1F,
            GridPosition = 0x20,
            DriverStatus = 0x21,
            ResultStatus = 0x22,
            PitLaneTimerActive = 0x23,
            PitLaneTimeInLaneInMs = 0x2524,
            PitStopTimerInMs = 0x2726,
            PitStopShouldServePen = 0x28,
            SpeedTrapFastestSpeed = 321.75f,
            SpeedTrapFastestLap = 0x29,
        };
        LapDataFields[] cars = [.. Enumerable.Repeat(new LapDataFields(), CarIndex), written];

        PacketLapData packet = MemoryMarshal.Read<PacketLapData>(SpecPacketBuilder.BuildLapData(new() { SessionUid = 42 }, cars, timeTrialPbCarIdx: 0x2A, timeTrialRivalCarIdx: 0x2B));
        LapData read = packet.LapData[CarIndex];

        Assert.Equal(42UL, packet.Header.SessionUid);
        Assert.Equal(written.LastLapTimeInMs, read.LastLapTimeInMs);
        Assert.Equal(written.CurrentLapTimeInMs, read.CurrentLapTimeInMs);
        Assert.Equal(written.Sector1TimeMsPart, read.Sector1TimeMsPart);
        Assert.Equal(written.Sector1TimeMinutesPart, read.Sector1TimeMinutesPart);
        Assert.Equal(written.Sector2TimeMsPart, read.Sector2TimeMsPart);
        Assert.Equal(written.Sector2TimeMinutesPart, read.Sector2TimeMinutesPart);
        Assert.Equal(written.DeltaToCarInFrontMsPart, read.DeltaToCarInFrontMsPart);
        Assert.Equal(written.DeltaToCarInFrontMinutesPart, read.DeltaToCarInFrontMinutesPart);
        Assert.Equal(written.DeltaToRaceLeaderMsPart, read.DeltaToRaceLeaderMsPart);
        Assert.Equal(written.DeltaToRaceLeaderMinutesPart, read.DeltaToRaceLeaderMinutesPart);
        Assert.Equal(written.LapDistance, read.LapDistance);
        Assert.Equal(written.TotalDistance, read.TotalDistance);
        Assert.Equal(written.SafetyCarDelta, read.SafetyCarDelta);
        Assert.Equal(written.CarPosition, read.CarPosition);
        Assert.Equal(written.CurrentLapNum, read.CurrentLapNum);
        Assert.Equal(written.PitStatus, read.PitStatus);
        Assert.Equal(written.NumPitStops, read.NumPitStops);
        Assert.Equal(written.Sector, read.Sector);
        Assert.Equal(written.CurrentLapInvalid, read.CurrentLapInvalid);
        Assert.Equal(written.Penalties, read.Penalties);
        Assert.Equal(written.TotalWarnings, read.TotalWarnings);
        Assert.Equal(written.CornerCuttingWarnings, read.CornerCuttingWarnings);
        Assert.Equal(written.NumUnservedDriveThroughPens, read.NumUnservedDriveThroughPens);
        Assert.Equal(written.NumUnservedStopGoPens, read.NumUnservedStopGoPens);
        Assert.Equal(written.GridPosition, read.GridPosition);
        Assert.Equal(written.DriverStatus, read.DriverStatus);
        Assert.Equal(written.ResultStatus, read.ResultStatus);
        Assert.Equal(written.PitLaneTimerActive, read.PitLaneTimerActive);
        Assert.Equal(written.PitLaneTimeInLaneInMs, read.PitLaneTimeInLaneInMs);
        Assert.Equal(written.PitStopTimerInMs, read.PitStopTimerInMs);
        Assert.Equal(written.PitStopShouldServePen, read.PitStopShouldServePen);
        Assert.Equal(written.SpeedTrapFastestSpeed, read.SpeedTrapFastestSpeed);
        Assert.Equal(written.SpeedTrapFastestLap, read.SpeedTrapFastestLap);
        Assert.Equal(0x2A, packet.TimeTrialPbCarIdx);
        Assert.Equal(0x2B, packet.TimeTrialRivalCarIdx);
    }

    [Fact]
    public void ParticipantsReadTakesEveryFieldFromItsSpecPosition()
    {
        ParticipantFields written = new()
        {
            AiControlled = 0x01,
            DriverId = 0x0302,
            NetworkId = 0x0504,
            TeamId = 0x0706,
            MyTeam = 0x08,
            RaceNumber = 0x09,
            Nationality = 0x0A,
            Name = "Alex Testdriver",
            YourTelemetry = 0x0B,
            ShowOnlineNames = 0x0C,
            TechLevel = 0x0E0D,
            Platform = 0x0F,
            NumColours = 0x10,
            LiveryColours = [new(0x11, 0x12, 0x13), new(0x14, 0x15, 0x16), new(0x17, 0x18, 0x19), new(0x1A, 0x1B, 0x1C)],
        };
        ParticipantFields[] participants = [.. Enumerable.Repeat(new ParticipantFields(), CarIndex), written];

        PacketParticipantsData packet = MemoryMarshal.Read<PacketParticipantsData>(SpecPacketBuilder.BuildParticipants(new() { SessionUid = 42 }, numActiveCars: 0x1D, participants));
        ParticipantData read = packet.Participants[CarIndex];

        Assert.Equal(42UL, packet.Header.SessionUid);
        Assert.Equal(0x1D, packet.NumActiveCars);
        Assert.Equal(written.AiControlled, read.AiControlled);
        Assert.Equal(written.DriverId, read.DriverId);
        Assert.Equal(written.NetworkId, read.NetworkId);
        Assert.Equal(written.TeamId, read.TeamId);
        Assert.Equal(written.MyTeam, read.MyTeam);
        Assert.Equal(written.RaceNumber, read.RaceNumber);
        Assert.Equal(written.Nationality, read.Nationality);
        ReadOnlySpan<byte> name = read.Name;
        Assert.Equal("Alex Testdriver"u8.ToArray(), name[.."Alex Testdriver"u8.Length].ToArray());
        Assert.Equal(written.YourTelemetry, read.YourTelemetry);
        Assert.Equal(written.ShowOnlineNames, read.ShowOnlineNames);
        Assert.Equal(written.TechLevel, read.TechLevel);
        Assert.Equal(written.Platform, read.Platform);
        Assert.Equal(written.NumColours, read.NumColours);

        for (int index = 0; index < written.LiveryColours.Count; index++)
        {
            Assert.Equal(written.LiveryColours[index], new LiveryColourFields(read.LiveryColours[index].Red, read.LiveryColours[index].Green, read.LiveryColours[index].Blue));
        }
    }
}
