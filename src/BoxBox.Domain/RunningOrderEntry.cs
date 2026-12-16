namespace BoxBox.Domain;

public sealed record RunningOrderEntry(
    int? Position,
    PitStatus? PitStatus,
    ResultStatus? ResultStatus,
    CurrentLap CurrentLap,
    Timing Timing,
    Penalties Penalties);
