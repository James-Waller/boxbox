using System.Collections.Immutable;
using System.Globalization;
using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Formats.Format2026;

internal sealed class LapDataParser : IPacketParser
{
    private const int MillisecondsPerSecond = 1_000;

    private const int MillisecondsPerMinute = 60 * MillisecondsPerSecond;

    private const byte ResultStatusInvalid = 0;

    private const byte ResultStatusInactive = 1;

    public PacketId PacketId => PacketId.LapData;

    public int SizeBytes => PacketLapData.SizeBytes;

    public SessionUpdate Parse(ReadOnlySpan<byte> packet, ReportReadFailure report)
    {
        PacketLapData lapData = PacketLapData.Read(packet);
        ReadOnlySpan<LapData> cars = lapData.LapData;
        ImmutableArray<RunningOrderEntry?>.Builder entries = ImmutableArray.CreateBuilder<RunningOrderEntry?>(cars.Length);

        for (int carIndex = 0; carIndex < cars.Length; carIndex++)
        {
            entries.Add(ToRunningOrderEntry(cars[carIndex], carIndex, report));
        }

        return new RunningOrderUpdate(lapData.Header.SessionUid, entries.MoveToImmutable());
    }

    private static RunningOrderEntry? ToRunningOrderEntry(in LapData car, int carIndex, ReportReadFailure report)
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
            Timing: new Timing(
                GapToCarAheadMs: NullIfZero(CombineSplitTimeMs(car.DeltaToCarInFrontMsPart, car.DeltaToCarInFrontMinutesPart)),
                GapToLeaderMs: NullIfZero(CombineSplitTimeMs(car.DeltaToRaceLeaderMsPart, car.DeltaToRaceLeaderMinutesPart)),
                LastLapTimeMs: car.LastLapTimeInMs == 0 ? null : ToTimeMs(car.LastLapTimeInMs, "m_lastLapTimeInMS", carIndex, report)),
            Penalties: new Penalties(
                TimePenaltyMs: car.Penalties * MillisecondsPerSecond,
                UnservedDriveThroughCount: car.NumUnservedDriveThroughPens,
                UnservedStopGoCount: car.NumUnservedStopGoPens,
                WarningCount: car.TotalWarnings,
                CornerCuttingWarningCount: car.CornerCuttingWarnings));
    }

    private static int CombineSplitTimeMs(ushort msPart, byte minutesPart) => (minutesPart * MillisecondsPerMinute) + msPart;

    private static int? NullIfZero(int value) => value == 0 ? null : value;

    private static PitStatus? ToPitStatus(byte value, int carIndex, ReportReadFailure report) =>
        value switch
        {
            0 => PitStatus.None,
            1 => PitStatus.InPitLane,
            2 => PitStatus.InPitBox,
            _ => ReportUnknownValue<PitStatus>("m_pitStatus", value, carIndex, report),
        };

    private static ResultStatus? ToResultStatus(byte value, int carIndex, ReportReadFailure report) =>
        value switch
        {
            2 => ResultStatus.Running,
            3 => ResultStatus.Finished,
            4 => ResultStatus.DidNotFinish,
            5 => ResultStatus.Disqualified,
            6 => ResultStatus.NotClassified,
            7 => ResultStatus.Retired,
            _ => ReportUnknownValue<ResultStatus>("m_resultStatus", value, carIndex, report),
        };

    private static int? ToTimeMs(uint value, string fieldName, int carIndex, ReportReadFailure report)
    {
        if (value <= int.MaxValue)
        {
            return (int)value;
        }

        report(UnknownValue(fieldName, value.ToString(CultureInfo.InvariantCulture), carIndex));
        return null;
    }

    private static float? ToDistanceM(float value, int carIndex, ReportReadFailure report)
    {
        if (float.IsFinite(value))
        {
            return value;
        }

        report(UnknownValue("m_lapDistance", value.ToString(CultureInfo.InvariantCulture), carIndex));
        return null;
    }

    private static T? ReportUnknownValue<T>(string fieldName, byte value, int carIndex, ReportReadFailure report)
        where T : struct
    {
        report(UnknownValue(fieldName, value.ToString(CultureInfo.InvariantCulture), carIndex));
        return null;
    }

    private static ReadFailedEventArgs UnknownValue(string fieldName, string fieldValue, int carIndex) =>
        new(ReadFailure.UnknownValue)
        {
            PacketId = (byte)PacketId.LapData,
            CarIndex = carIndex,
            FieldName = fieldName,
            FieldValue = fieldValue,
        };
}
