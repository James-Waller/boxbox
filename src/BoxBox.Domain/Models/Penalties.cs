namespace BoxBox.Domain.Models;

public sealed record Penalties(
    int TimePenaltyMs,
    int UnservedDriveThroughCount,
    int UnservedStopGoCount,
    int WarningCount,
    int CornerCuttingWarningCount);
