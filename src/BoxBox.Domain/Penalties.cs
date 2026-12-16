namespace BoxBox.Domain;

public sealed record Penalties(
    int TimePenaltyMs,
    int UnservedDriveThroughCount,
    int UnservedStopGoCount,
    int WarningCount,
    int CornerCuttingWarningCount);
