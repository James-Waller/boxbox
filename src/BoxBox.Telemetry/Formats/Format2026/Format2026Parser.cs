using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Formats.Format2026;

internal sealed class Format2026Parser : IPacketParser
{
    public ushort PacketFormat => 2026;

    public int HeaderSize => PacketHeader.Size;

    public void Parse(ReadOnlySpan<byte> packet)
    {
    }
}
