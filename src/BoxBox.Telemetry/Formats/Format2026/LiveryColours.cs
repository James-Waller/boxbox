using System.Runtime.CompilerServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[InlineArray(PacketLimits.MaxLiveryColours)]
internal struct LiveryColours
{
    private LiveryColour _element;
}
