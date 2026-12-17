namespace BoxBox.Telemetry.Testing;

public sealed record LapDataFields
{
    public uint LastLapTimeInMs { get; init; }

    public uint CurrentLapTimeInMs { get; init; }

    public ushort Sector1TimeMsPart { get; init; }

    public byte Sector1TimeMinutesPart { get; init; }

    public ushort Sector2TimeMsPart { get; init; }

    public byte Sector2TimeMinutesPart { get; init; }

    public ushort DeltaToCarInFrontMsPart { get; init; }

    public byte DeltaToCarInFrontMinutesPart { get; init; }

    public ushort DeltaToRaceLeaderMsPart { get; init; }

    public byte DeltaToRaceLeaderMinutesPart { get; init; }

    public float LapDistance { get; init; }

    public float TotalDistance { get; init; }

    public float SafetyCarDelta { get; init; }

    public byte CarPosition { get; init; } = 1;

    public byte CurrentLapNum { get; init; } = 1;

    public byte PitStatus { get; init; }

    public byte NumPitStops { get; init; }

    public byte Sector { get; init; }

    public byte CurrentLapInvalid { get; init; }

    public byte Penalties { get; init; }

    public byte TotalWarnings { get; init; }

    public byte CornerCuttingWarnings { get; init; }

    public byte NumUnservedDriveThroughPens { get; init; }

    public byte NumUnservedStopGoPens { get; init; }

    public byte GridPosition { get; init; }

    public byte DriverStatus { get; init; }

    public byte ResultStatus { get; init; } = 2;

    public byte PitLaneTimerActive { get; init; }

    public ushort PitLaneTimeInLaneInMs { get; init; }

    public ushort PitStopTimerInMs { get; init; }

    public byte PitStopShouldServePen { get; init; }

    public float SpeedTrapFastestSpeed { get; init; }

    public byte SpeedTrapFastestLap { get; init; } = 255;
}
