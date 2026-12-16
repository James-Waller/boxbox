using System.Globalization;
using System.Text;

namespace BoxBox.Domain;

public sealed record Driver(
    string? Name,
    string? TeamName,
    RgbColour? LiveryColour,
    int? RaceNumber,
    bool IsAiControlled,
    bool IsTelemetryVisible)
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append(
            CultureInfo.InvariantCulture,
            $"{nameof(TeamName)} = {TeamName}, {nameof(LiveryColour)} = {LiveryColour}, {nameof(RaceNumber)} = {RaceNumber}, {nameof(IsAiControlled)} = {IsAiControlled}, {nameof(IsTelemetryVisible)} = {IsTelemetryVisible}");
        return true;
    }
}
