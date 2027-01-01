using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Formats.Format2026;
using BoxBox.Telemetry.Testing;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class LapDataParserTests
{
    private const ulong SessionUid = 0x1234_5678_9ABC_DEF0;

    private readonly Format2026Parser _parser = new();

    private readonly List<ReadFailedEventArgs> _failures = [];

    [Fact]
    public void EveryFieldReachesTheRunningOrderInBoxBoxsUnits()
    {
        LapDataFields car = new()
        {
            LastLapTimeInMs = 91_234,
            CurrentLapTimeInMs = 45_678,
            DeltaToCarInFrontMsPart = 1_250,
            DeltaToCarInFrontMinutesPart = 0,
            DeltaToRaceLeaderMsPart = 4_321,
            DeltaToRaceLeaderMinutesPart = 1,
            LapDistance = 2_345.5f,
            CarPosition = 3,
            CurrentLapNum = 12,
            PitStatus = 0,
            CurrentLapInvalid = 0,
            Penalties = 5,
            TotalWarnings = 2,
            CornerCuttingWarnings = 1,
            NumUnservedDriveThroughPens = 1,
            NumUnservedStopGoPens = 2,
            ResultStatus = 2,
        };

        RunningOrderUpdate update = Parse(car);

        Assert.Equal(SessionUid, update.SessionId);
        Assert.Equal(SpecPacketBuilder.MaxCarsFromSpecConstants, update.Entries.Length);
        Assert.Equal(
            new RunningOrderEntry(
                Position: 3,
                PitStatus: PitStatus.None,
                ResultStatus: ResultStatus.Running,
                CurrentLap: new CurrentLap(Number: 12, DistanceM: 2_345.5f, TimeMs: 45_678, IsValid: true),
                Timing: new Timing(GapToCarAheadMs: 1_250, GapToLeaderMs: 64_321, LastLapTimeMs: 91_234),
                Penalties: new Penalties(TimePenaltyMs: 5_000, UnservedDriveThroughCount: 1, UnservedStopGoCount: 2, WarningCount: 2, CornerCuttingWarningCount: 1)),
            update.Entries[0]);
        Assert.Empty(_failures);
    }

    [Fact]
    public void ZerosThatMeanNothingYetBecomeNull()
    {
        RunningOrderUpdate update = Parse(new LapDataFields { LastLapTimeInMs = 0, CarPosition = 0 });

        RunningOrderEntry entry = Assert.IsType<RunningOrderEntry>(update.Entries[0]);
        Assert.Null(entry.Position);
        Assert.Equal(new Timing(GapToCarAheadMs: null, GapToLeaderMs: null, LastLapTimeMs: null), entry.Timing);
    }

    [Fact]
    public void RealZerosAreKept()
    {
        RunningOrderUpdate update = Parse(new LapDataFields { CurrentLapNum = 0, CurrentLapTimeInMs = 0, LapDistance = 0 });

        RunningOrderEntry entry = Assert.IsType<RunningOrderEntry>(update.Entries[0]);
        Assert.Equal(new CurrentLap(Number: 0, DistanceM: 0, TimeMs: 0, IsValid: true), entry.CurrentLap);
        Assert.Equal(new Penalties(0, 0, 0, 0, 0), entry.Penalties);
    }

    [Fact]
    public void NegativeDistanceBeforeTheLineIsKept()
    {
        RunningOrderUpdate update = Parse(new LapDataFields { LapDistance = -120.5f });

        Assert.Equal(-120.5f, update.Entries[0]!.CurrentLap.DistanceM);
    }

    [Fact]
    public void GapsOverAMinuteCombineMinutesAndMilliseconds()
    {
        RunningOrderUpdate update = Parse(new LapDataFields
        {
            DeltaToCarInFrontMsPart = 0,
            DeltaToCarInFrontMinutesPart = 2,
            DeltaToRaceLeaderMsPart = 59_999,
            DeltaToRaceLeaderMinutesPart = 3,
        });

        Assert.Equal(new Timing(GapToCarAheadMs: 120_000, GapToLeaderMs: 239_999, LastLapTimeMs: null), update.Entries[0]!.Timing);
    }

    [Theory]
    [InlineData(65_486, 0, -50)]
    [InlineData(65_486, 255, -50)]
    [InlineData(65_535, 0, -1)]
    [InlineData(60_000, 0, -5_536)]
    public void WrappedGapsAreNegative(int msPart, int minutesPart, int gapMs)
    {
        RunningOrderUpdate update = Parse(new LapDataFields
        {
            DeltaToCarInFrontMsPart = (ushort)msPart,
            DeltaToCarInFrontMinutesPart = (byte)minutesPart,
            DeltaToRaceLeaderMsPart = (ushort)msPart,
            DeltaToRaceLeaderMinutesPart = (byte)minutesPart,
        });

        Assert.Equal(new Timing(GapToCarAheadMs: gapMs, GapToLeaderMs: gapMs, LastLapTimeMs: null), update.Entries[0]!.Timing);
    }

    [Theory]
    [InlineData(0, PitStatus.None)]
    [InlineData(1, PitStatus.InPitLane)]
    [InlineData(2, PitStatus.InPitBox)]
    public void PitStatusIsReadInBoxBoxsWords(byte value, PitStatus expected)
    {
        RunningOrderUpdate update = Parse(new LapDataFields { PitStatus = value });

        Assert.Equal(expected, update.Entries[0]!.PitStatus);
    }

    [Theory]
    [InlineData(2, ResultStatus.Running)]
    [InlineData(3, ResultStatus.Finished)]
    [InlineData(4, ResultStatus.DidNotFinish)]
    [InlineData(5, ResultStatus.Disqualified)]
    [InlineData(6, ResultStatus.NotClassified)]
    [InlineData(7, ResultStatus.Retired)]
    public void ResultStatusIsReadInBoxBoxsWords(byte value, ResultStatus expected)
    {
        RunningOrderUpdate update = Parse(new LapDataFields { ResultStatus = value });

        Assert.Equal(expected, update.Entries[0]!.ResultStatus);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void InvalidOrInactiveCarHasNoEntry(byte resultStatus)
    {
        RunningOrderUpdate update = Parse(new LapDataFields { ResultStatus = resultStatus, CarPosition = 4 });

        Assert.Null(update.Entries[0]);
    }

    [Fact]
    public void SlotsTheGameLeavesEmptyHaveNoEntry()
    {
        RunningOrderUpdate update = Parse(new LapDataFields());

        Assert.All(update.Entries.Skip(1), Assert.Null);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(255)]
    public void AnyNonZeroLapInvalidFlagMeansInvalid(byte currentLapInvalid)
    {
        RunningOrderUpdate update = Parse(new LapDataFields { CurrentLapInvalid = currentLapInvalid });

        Assert.False(update.Entries[0]!.CurrentLap.IsValid);
    }

    [Fact]
    public void UnknownPitStatusIsNullAndReportedWhileTheRestOfThePacketIsKept()
    {
        RunningOrderUpdate update = Parse(new LapDataFields(), new LapDataFields { PitStatus = 9, CarPosition = 2 });

        Assert.Equal(PitStatus.None, update.Entries[0]!.PitStatus);
        RunningOrderEntry entry = Assert.IsType<RunningOrderEntry>(update.Entries[1]);
        Assert.Null(entry.PitStatus);
        Assert.Equal(2, entry.Position);
        AssertUnknownValueReported("m_pitStatus", "9", carIndex: 1);
    }

    [Fact]
    public void UnknownResultStatusIsNullAndReportedButTheCarStillCountsAsActive()
    {
        RunningOrderUpdate update = Parse(new LapDataFields { ResultStatus = 8, CarPosition = 6 });

        RunningOrderEntry entry = Assert.IsType<RunningOrderEntry>(update.Entries[0]);
        Assert.Null(entry.ResultStatus);
        Assert.Equal(6, entry.Position);
        AssertUnknownValueReported("m_resultStatus", "8", carIndex: 0);
    }

    [Theory]
    [InlineData(float.NaN, "NaN")]
    [InlineData(float.PositiveInfinity, "Infinity")]
    [InlineData(float.NegativeInfinity, "-Infinity")]
    public void NonFiniteLapDistanceIsNullAndReported(float lapDistance, string reported)
    {
        RunningOrderUpdate update = Parse(new LapDataFields { LapDistance = lapDistance });

        Assert.Null(update.Entries[0]!.CurrentLap.DistanceM);
        AssertUnknownValueReported("m_lapDistance", reported, carIndex: 0);
    }

    [Fact]
    public void CurrentLapTimeTooLongForTheModelIsNullAndReportedWhileTheRestOfThePacketIsKept()
    {
        RunningOrderUpdate update = Parse(new LapDataFields(), new LapDataFields { CurrentLapTimeInMs = uint.MaxValue, LastLapTimeInMs = 91_234 });

        Assert.Equal(0, update.Entries[0]!.CurrentLap.TimeMs);
        RunningOrderEntry entry = Assert.IsType<RunningOrderEntry>(update.Entries[1]);
        Assert.Null(entry.CurrentLap.TimeMs);
        Assert.Equal(91_234, entry.Timing.LastLapTimeMs);
        AssertUnknownValueReported("m_currentLapTimeInMS", "4294967295", carIndex: 1);
    }

    [Fact]
    public void LastLapTimeTooLongForTheModelIsNullAndReportedWhileTheRestOfThePacketIsKept()
    {
        RunningOrderUpdate update = Parse(new LapDataFields(), new LapDataFields { LastLapTimeInMs = (uint)int.MaxValue + 1, CurrentLapTimeInMs = 45_678 });

        Assert.NotNull(update.Entries[0]);
        RunningOrderEntry entry = Assert.IsType<RunningOrderEntry>(update.Entries[1]);
        Assert.Null(entry.Timing.LastLapTimeMs);
        Assert.Equal(45_678, entry.CurrentLap.TimeMs);
        AssertUnknownValueReported("m_lastLapTimeInMS", "2147483648", carIndex: 1);
    }

    [Fact]
    public void LongestTimeThatFitsIsKept()
    {
        RunningOrderUpdate update = Parse(new LapDataFields { CurrentLapTimeInMs = int.MaxValue, LastLapTimeInMs = int.MaxValue });

        Assert.Equal(int.MaxValue, update.Entries[0]!.CurrentLap.TimeMs);
        Assert.Equal(int.MaxValue, update.Entries[0]!.Timing.LastLapTimeMs);
        Assert.Empty(_failures);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void LapDataOfTheWrongSizeIsReportedAndSkipped(int sizeChangeBytes)
    {
        byte[] packet = SpecPacketBuilder.BuildLapData(new(), [new()]);
        Array.Resize(ref packet, packet.Length + sizeChangeBytes);

        SessionUpdate? update = _parser.Parse(packet, _failures.Add);

        Assert.Null(update);
        ReadFailedEventArgs failure = Assert.Single(_failures);
        Assert.Equal(ReadFailure.WrongSize, failure.Failure);
        Assert.Equal(SpecPacketBuilder.LapDataPacketId, failure.PacketId);
        Assert.Equal(packet.Length, failure.PacketSizeBytes);
    }

    [Fact]
    public void PacketTypesBoxBoxDoesNotReadYetGiveNoUpdate()
    {
        SessionUpdate? update = _parser.Parse(SpecPacketBuilder.BuildPacket(new() { PacketId = 6 }, packetSizeBytes: 1448), _failures.Add);

        Assert.Null(update);
        Assert.Empty(_failures);
    }

    [Fact]
    public void PlayersCarComesFromTheHeader()
    {
        RunningOrderUpdate update = Parse(new HeaderFields { SessionUid = SessionUid, PlayerCarIndex = 21 }, new LapDataFields());

        Assert.Equal(21, update.PlayerCarIndex);
        Assert.Empty(_failures);
    }

    [Fact]
    public void PlayersCarBeyondTheSlotsIsReportedAndNull()
    {
        RunningOrderUpdate update = Parse(new HeaderFields { SessionUid = SessionUid, PlayerCarIndex = 255 }, new LapDataFields());

        Assert.Null(update.PlayerCarIndex);
        AssertUnknownValueReported("m_playerCarIndex", "255", carIndex: null);
    }

    private RunningOrderUpdate Parse(params LapDataFields[] cars) => Parse(new HeaderFields { SessionUid = SessionUid }, cars);

    private RunningOrderUpdate Parse(HeaderFields header, params LapDataFields[] cars) =>
        Assert.IsType<RunningOrderUpdate>(_parser.Parse(SpecPacketBuilder.BuildLapData(header, cars), _failures.Add));

    private void AssertUnknownValueReported(string fieldName, string fieldValue, int? carIndex)
    {
        ReadFailedEventArgs failure = Assert.Single(_failures);
        Assert.Equal(ReadFailure.UnknownValue, failure.Failure);
        Assert.Null(failure.PacketFormat);
        Assert.Equal(SpecPacketBuilder.LapDataPacketId, failure.PacketId);
        Assert.Equal(carIndex, failure.CarIndex);
        Assert.Equal(fieldName, failure.FieldName);
        Assert.Equal(fieldValue, failure.FieldValue);
    }
}
