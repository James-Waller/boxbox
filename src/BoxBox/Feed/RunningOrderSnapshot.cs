using BoxBox.Domain.Models;

namespace BoxBox.Feed;

internal sealed record RunningOrderSnapshot(IReadOnlyList<CarTiming> Cars)
{
    public static RunningOrderSnapshot From(Session? session) =>
        new([.. (session?.Cars ?? []).Where(car => car.Timing is not null).Select(ToCarTiming)]);

    private static CarTiming ToCarTiming(Car car) =>
        new(
            car.CarIndex,
            car.Position,
            car.ResultStatus,
            car.PitStatus,
            car.Timing?.GapToCarAheadMs,
            car.Timing?.GapToLeaderMs,
            car.Timing?.LastLapTimeMs);
}
