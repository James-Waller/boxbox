using BoxBox.Telemetry.Counting;
using BoxBox.Telemetry.Formats;
using BoxBox.Telemetry.Routing;
using BoxBox.Telemetry.Tests.Support;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class PacketRouterTests
{
    private readonly PacketCounters _counters = new();

    [Fact]
    public void PacketReachesParserForItsFormat()
    {
        using RecordingParser format2025 = new(packetFormat: 2025);
        using RecordingParser format2026 = new(packetFormat: 2026);
        PacketRouter router = new([format2025, format2026], _counters);
        byte[] packet = SpecPacketBuilder.BuildPacket(new() { PacketFormat = 2026, PacketId = 2 }, packetSizeBytes: 1399);

        router.Route(packet);

        Assert.Empty(format2025.Packets);
        Assert.Equal(packet, Assert.Single(format2026.Packets));
        Assert.Equal(new TelemetryCounts(Received: 0, Dropped: 0, Parsed: 1, UnsupportedFormat: 0, TooShort: 0), _counters.TakeSnapshot());
    }

    [Fact]
    public void PacketInUnsupportedFormatIsCountedAndSkipped()
    {
        using RecordingParser format2026 = new();
        PacketRouter router = new([format2026], _counters);

        router.Route(SpecPacketBuilder.BuildHeader(new() { PacketFormat = 2025 }));

        Assert.Empty(format2026.Packets);
        Assert.Equal(new TelemetryCounts(Received: 0, Dropped: 0, Parsed: 0, UnsupportedFormat: 1, TooShort: 0), _counters.TakeSnapshot());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(SpecPacketBuilder.HeaderSizeBytesFromSpecFieldTable - 1)]
    public void PacketTooShortForHeaderIsCountedAndSkipped(int length)
    {
        PacketRouter router = new(PacketFormats.CreateSupportedParsers(), _counters);
        byte[] header = SpecPacketBuilder.BuildHeader(new());

        router.Route(header.AsSpan(0, length));

        Assert.Equal(new TelemetryCounts(Received: 0, Dropped: 0, Parsed: 0, UnsupportedFormat: 0, TooShort: 1), _counters.TakeSnapshot());
    }

    [Fact]
    public void SupportedFormatsParseFormat2026()
    {
        PacketRouter router = new(PacketFormats.CreateSupportedParsers(), _counters);

        router.Route(SpecPacketBuilder.BuildHeader(new() { PacketFormat = 2026 }));

        Assert.Equal(1, _counters.TakeSnapshot().Parsed);
    }
}
