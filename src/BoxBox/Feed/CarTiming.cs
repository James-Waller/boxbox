using BoxBox.Domain.Models;

namespace BoxBox.Feed;

internal sealed record CarTiming(
    int CarIndex,
    int? Position,
    ResultStatus? ResultStatus,
    PitStatus? PitStatus,
    int? GapToCarAheadMs,
    int? GapToLeaderMs,
    int? LastLapTimeMs);
