namespace BoxBox.Domain;

public sealed record Timing(int? GapToCarAheadMs, int? GapToLeaderMs, int? LastLapTimeMs);
