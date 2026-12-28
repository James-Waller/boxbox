using BoxBox.Domain.Models;

namespace BoxBox.Feed;

internal sealed record DriverEntry(int CarIndex, string? Name, string? Code, int? RaceNumber, IReadOnlyList<RgbColour> LiveryColours);
