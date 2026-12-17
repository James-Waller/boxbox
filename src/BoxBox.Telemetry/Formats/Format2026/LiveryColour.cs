using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly struct LiveryColour
{
    public readonly byte Red;
    public readonly byte Green;
    public readonly byte Blue;
}
