using BoxBox.Domain.Models;

namespace BoxBox.Feed;

internal sealed record DriverList(int? PlayerCarIndex, IReadOnlyList<DriverEntry> Cars)
{
    public static DriverList From(Session? session) =>
        new(
            session?.PlayerCarIndex,
            [.. (session?.Cars ?? [])
                .Where(car => car.Driver is not null)
                .Select(car => new DriverEntry(car.CarIndex, car.Driver!.Name, car.Driver.RaceNumber, car.Driver.LiveryColours))]);
}
