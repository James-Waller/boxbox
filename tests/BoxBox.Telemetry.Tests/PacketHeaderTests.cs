using System.Runtime.CompilerServices;
using BoxBox.Telemetry.Formats.Format2026;
using BoxBox.Telemetry.Tests.Support;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class PacketHeaderTests
{
    [Fact]
    public void HeaderSizeMatchesSpecFieldTable()
    {
        Assert.Equal(SpecPacketBuilder.HeaderSizeBytesFromSpecFieldTable, Unsafe.SizeOf<PacketHeader>());
        Assert.Equal(SpecPacketBuilder.HeaderSizeBytesFromSpecFieldTable, PacketHeader.SizeBytes);
    }

    [Fact]
    public void SpecBuilderWritesHeaderOfSpecSize()
    {
        Assert.Equal(SpecPacketBuilder.HeaderSizeBytesFromSpecFieldTable, SpecPacketBuilder.BuildHeader(new()).Length);
    }

    [Fact]
    public void ReadTakesEveryFieldFromItsSpecPosition()
    {
        HeaderFields written = new()
        {
            PacketFormat = 0x0201,
            GameYear = 0x03,
            GameMajorVersion = 0x04,
            GameMinorVersion = 0x05,
            PacketVersion = 0x06,
            PacketId = 0x07,
            SessionUid = 0x0F0E_0D0C_0B0A_0908,
            SessionTime = 1234.5f,
            FrameIdentifier = 0x1716_1514,
            OverallFrameIdentifier = 0x1B1A_1918,
            PlayerCarIndex = 0x1C,
            SecondaryPlayerCarIndex = 0x1D,
        };

        PacketHeader header = PacketHeader.Read(SpecPacketBuilder.BuildHeader(written));

        Assert.Equal(written.PacketFormat, header.PacketFormat);
        Assert.Equal(written.GameYear, header.GameYear);
        Assert.Equal(written.GameMajorVersion, header.GameMajorVersion);
        Assert.Equal(written.GameMinorVersion, header.GameMinorVersion);
        Assert.Equal(written.PacketVersion, header.PacketVersion);
        Assert.Equal(written.PacketId, header.PacketId);
        Assert.Equal(written.SessionUid, header.SessionUid);
        Assert.Equal(written.SessionTime, header.SessionTime);
        Assert.Equal(written.FrameIdentifier, header.FrameIdentifier);
        Assert.Equal(written.OverallFrameIdentifier, header.OverallFrameIdentifier);
        Assert.Equal(written.PlayerCarIndex, header.PlayerCarIndex);
        Assert.Equal(written.SecondaryPlayerCarIndex, header.SecondaryPlayerCarIndex);
    }
}
