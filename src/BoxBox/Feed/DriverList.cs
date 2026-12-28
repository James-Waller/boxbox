using BoxBox.Domain.Models;

namespace BoxBox.Feed;

internal sealed record DriverList(int? PlayerCarIndex, IReadOnlyList<DriverEntry> Cars)
{
    public static DriverList From(Session? session) =>
        new(
            session?.PlayerCarIndex,
            [.. (session?.Cars ?? [])
                .Select(car => car.Driver is { } driver
                    ? new DriverEntry(car.CarIndex, driver.Name, DriverCode.FromName(driver.Name), driver.RaceNumber, driver.LiveryColours)
                    : null)
                .OfType<DriverEntry>()]);
}
