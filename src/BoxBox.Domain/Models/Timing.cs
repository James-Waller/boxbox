namespace BoxBox.Domain.Models;

public sealed record Timing(int? GapToCarAheadMs, int? GapToLeaderMs, int? LastLapTimeMs);
