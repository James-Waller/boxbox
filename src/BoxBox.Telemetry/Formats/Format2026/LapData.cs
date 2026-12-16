using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly struct LapData
{
    public readonly uint LastLapTimeInMs;
    public readonly uint CurrentLapTimeInMs;
    public readonly ushort Sector1TimeMsPart;
    public readonly byte Sector1TimeMinutesPart;
    public readonly ushort Sector2TimeMsPart;
    public readonly byte Sector2TimeMinutesPart;
    public readonly ushort DeltaToCarInFrontMsPart;
    public readonly byte DeltaToCarInFrontMinutesPart;
    public readonly ushort DeltaToRaceLeaderMsPart;
    public readonly byte DeltaToRaceLeaderMinutesPart;
    public readonly float LapDistance;
    public readonly float TotalDistance;
    public readonly float SafetyCarDelta;
    public readonly byte CarPosition;
    public readonly byte CurrentLapNum;
    public readonly byte PitStatus;
    public readonly byte NumPitStops;
    public readonly byte Sector;
    public readonly byte CurrentLapInvalid;
    public readonly byte Penalties;
    public readonly byte TotalWarnings;
    public readonly byte CornerCuttingWarnings;
    public readonly byte NumUnservedDriveThroughPens;
    public readonly byte NumUnservedStopGoPens;
    public readonly byte GridPosition;
    public readonly byte DriverStatus;
    public readonly byte ResultStatus;
    public readonly byte PitLaneTimerActive;
    public readonly ushort PitLaneTimeInLaneInMs;
    public readonly ushort PitStopTimerInMs;
    public readonly byte PitStopShouldServePen;
    public readonly float SpeedTrapFastestSpeed;
    public readonly byte SpeedTrapFastestLap;
}
