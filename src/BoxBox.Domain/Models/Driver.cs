using System.Globalization;

namespace BoxBox.Domain.Models;

public sealed record Driver(
    string? Name,
    string? TeamName,
    RgbColour? LiveryColour,
    int? RaceNumber,
    bool IsAiControlled,
    bool IsTelemetryVisible)
{
    public override string ToString() =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{nameof(Driver)} {{ {nameof(TeamName)} = {TeamName}, {nameof(LiveryColour)} = {LiveryColour}, {nameof(RaceNumber)} = {RaceNumber}, {nameof(IsAiControlled)} = {IsAiControlled}, {nameof(IsTelemetryVisible)} = {IsTelemetryVisible} }}");
}
