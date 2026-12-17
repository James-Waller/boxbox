using BoxBox.Telemetry.Formats.Format2026;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Formats;

internal static class PacketFormats
{
    public static IFormatParser[] CreateSupportedParsers() => [new Format2026Parser()];
}
