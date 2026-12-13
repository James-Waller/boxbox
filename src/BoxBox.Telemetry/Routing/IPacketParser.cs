namespace BoxBox.Telemetry.Routing;

internal interface IPacketParser
{
    ushort PacketFormat { get; }

    int HeaderSize { get; }

    void Parse(ReadOnlySpan<byte> packet);
}
