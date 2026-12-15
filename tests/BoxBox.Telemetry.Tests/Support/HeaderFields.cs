namespace BoxBox.Telemetry.Tests.Support;

internal sealed record HeaderFields
{
    public ushort PacketFormat { get; init; } = 2026;

    public byte GameYear { get; init; } = 25;

    public byte GameMajorVersion { get; init; } = 1;

    public byte GameMinorVersion { get; init; }

    public byte PacketVersion { get; init; } = 1;

    public byte PacketId { get; init; }

    public ulong SessionUid { get; init; }

    public float SessionTime { get; init; }

    public uint FrameIdentifier { get; init; }

    public uint OverallFrameIdentifier { get; init; }

    public byte PlayerCarIndex { get; init; }

    public byte SecondaryPlayerCarIndex { get; init; } = 255;
}
