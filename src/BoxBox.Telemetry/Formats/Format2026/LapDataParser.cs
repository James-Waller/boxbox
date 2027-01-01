using System.Collections.Immutable;
using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Formats.Format2026;

internal sealed class LapDataParser : PacketParser<PacketLapData>
{
    private const int MillisecondsPerSecond = 1_000;

    private const int MillisecondsPerMinute = 60 * MillisecondsPerSecond;

    private const int MillisecondsPartRange = ushort.MaxValue + 1;

    private const byte ResultStatusInvalid = 0;

    private const byte ResultStatusInactive = 1;

    public override PacketId PacketId => PacketId.LapData;

    protected override SessionUpdate Parse(in PacketLapData packet, ReportReadFailure report)
    {
        ReadOnlySpan<LapData> cars = packet.LapData;
        ImmutableArray<RunningOrderEntry?>.Builder entries = ImmutableArray.CreateBuilder<RunningOrderEntry?>(cars.Length);

        for (int carIndex = 0; carIndex < cars.Length; carIndex++)
        {
            entries.Add(ToRunningOrderEntry(cars[carIndex], carIndex, report));
        }

        return new RunningOrderUpdate(packet.Header.SessionUid, entries.MoveToImmutable(), ToPlayerCarIndex(packet.Header.PlayerCarIndex, cars.Length, report));
    }

    private int? ToPlayerCarIndex(byte value, int slotCount, ReportReadFailure report)
    {
        if (value < slotCount)
        {
            return value;
        }

        ReportUnknownValue("m_playerCarIndex", value, carIndex: null, report);
        return null;
    }

    private RunningOrderEntry? ToRunningOrderEntry(in LapData car, int carIndex, ReportReadFailure report)
    {
        if (car.ResultStatus is ResultStatusInvalid or ResultStatusInactive)
        {
            return null;
        }

        return new RunningOrderEntry(
            Position: car.CarPosition == 0 ? null : car.CarPosition,
            PitStatus: ToPitStatus(car.PitStatus, carIndex, report),
            ResultStatus: ToResultStatus(car.ResultStatus, carIndex, report),
            CurrentLap: new CurrentLap(
                Number: car.CurrentLapNum,
                DistanceM: ToDistanceM(car.LapDistance, carIndex, report),
                TimeMs: ToTimeMs(car.CurrentLapTimeInMs, "m_currentLapTimeInMS", carIndex, report),
                IsValid: car.CurrentLapInvalid == 0),
            Timing: ToTiming(car, carIndex, report),
            Penalties: ToPenalties(car));
    }

    private static Penalties ToPenalties(in LapData car) =>
        new(
            TimePenaltyMs: car.Penalties * MillisecondsPerSecond,
            UnservedDriveThroughCount: car.NumUnservedDriveThroughPens,
            UnservedStopGoCount: car.NumUnservedStopGoPens,
            WarningCount: car.TotalWarnings,
            CornerCuttingWarningCount: car.CornerCuttingWarnings);

    private Timing ToTiming(in LapData car, int carIndex, ReportReadFailure report) =>
        new(
            GapToCarAheadMs: ToGapMs(car.DeltaToCarInFrontMsPart, car.DeltaToCarInFrontMinutesPart),
            GapToLeaderMs: ToGapMs(car.DeltaToRaceLeaderMsPart, car.DeltaToRaceLeaderMinutesPart),
            LastLapTimeMs: car.LastLapTimeInMs == 0 ? null : ToTimeMs(car.LastLapTimeInMs, "m_lastLapTimeInMS", carIndex, report));

    private static int? ToGapMs(ushort msPart, byte minutesPart) =>
        msPart switch
        {
            >= MillisecondsPerMinute => msPart - MillisecondsPartRange,
            0 when minutesPart == 0 => null,
            _ => CombineSplitTimeMs(msPart, minutesPart),
        };

    private static int CombineSplitTimeMs(ushort msPart, byte minutesPart) => (minutesPart * MillisecondsPerMinute) + msPart;

    private PitStatus? ToPitStatus(byte value, int carIndex, ReportReadFailure report)
    {
        PitStatus? pitStatus = value switch
        {
            0 => PitStatus.None,
            1 => PitStatus.InPitLane,
            2 => PitStatus.InPitBox,
            _ => null,
        };

        if (pitStatus is null)
        {
            ReportUnknownValue("m_pitStatus", value, carIndex, report);
        }

        return pitStatus;
    }

    private ResultStatus? ToResultStatus(byte value, int carIndex, ReportReadFailure report)
    {
        ResultStatus? resultStatus = value switch
        {
            2 => ResultStatus.Running,
            3 => ResultStatus.Finished,
            4 => ResultStatus.DidNotFinish,
            5 => ResultStatus.Disqualified,
            6 => ResultStatus.NotClassified,
            7 => ResultStatus.Retired,
            _ => null,
        };

        if (resultStatus is null)
        {
            ReportUnknownValue("m_resultStatus", value, carIndex, report);
        }

        return resultStatus;
    }

    private int? ToTimeMs(uint value, string fieldName, int carIndex, ReportReadFailure report)
    {
        if (value <= int.MaxValue)
        {
            return (int)value;
        }

        ReportUnknownValue(fieldName, value, carIndex, report);
        return null;
    }

    private float? ToDistanceM(float value, int carIndex, ReportReadFailure report)
    {
        if (float.IsFinite(value))
        {
            return value;
        }

        ReportUnknownValue("m_lapDistance", value, carIndex, report);
        return null;
    }
}
