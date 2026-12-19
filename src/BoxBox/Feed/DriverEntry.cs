using BoxBox.Domain.Models;

namespace BoxBox.Feed;

internal sealed record DriverEntry(int CarIndex, string? Name, int? RaceNumber, IReadOnlyList<RgbColour> LiveryColours);
