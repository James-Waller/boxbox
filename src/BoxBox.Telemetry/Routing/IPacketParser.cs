namespace BoxBox.Telemetry.Routing;

internal interface IPacketParser
{
    ushort PacketFormat { get; }

    int HeaderSizeBytes { get; }

    void Parse(ReadOnlySpan<byte> packet);
}
