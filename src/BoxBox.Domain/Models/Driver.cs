using System.Collections.Immutable;
using System.Globalization;

namespace BoxBox.Domain.Models;

public sealed record Driver(
    string? Name,
    string? TeamName,
    ImmutableArray<RgbColour> LiveryColours,
    int? RaceNumber,
    bool IsAiControlled,
    bool IsTelemetryVisible)
{
    public bool Equals(Driver? other) =>
        other is not null
        && Name == other.Name
        && TeamName == other.TeamName
        && LiveryColours.AsSpan().SequenceEqual(other.LiveryColours.AsSpan())
        && RaceNumber == other.RaceNumber
        && IsAiControlled == other.IsAiControlled
        && IsTelemetryVisible == other.IsTelemetryVisible;

    public override int GetHashCode() => HashCode.Combine(Name, TeamName, LiveryColours.Length, RaceNumber, IsAiControlled, IsTelemetryVisible);

    public override string ToString() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{nameof(Driver)} {{ {nameof(TeamName)} = {TeamName}, {nameof(LiveryColours)} = [{string.Join(", ", LiveryColours)}], {nameof(RaceNumber)} = {RaceNumber}, {nameof(IsAiControlled)} = {IsAiControlled}, {nameof(IsTelemetryVisible)} = {IsTelemetryVisible} }}");
}
