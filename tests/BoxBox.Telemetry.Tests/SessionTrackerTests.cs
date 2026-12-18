using BoxBox.Telemetry.Formats.Format2026;
using BoxBox.Telemetry.Receiving;
using BoxBox.Telemetry.Testing;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class SessionTrackerTests
{
    private const ulong FirstSessionUid = 0x1111;

    private const ulong SecondSessionUid = 0x2222;

    private readonly SessionTracker _tracker = new([new Format2026Parser()]);

    [Fact]
    public void FirstReadablePacketStartsSessionOne() =>
        Assert.Equal(new PacketSession(1, FirstSessionUid), _tracker.Track(Packet(FirstSessionUid)));

    [Fact]
    public void PacketsFromTheSameSessionKeepItsNumber()
    {
        _tracker.Track(Packet(FirstSessionUid));

        Assert.Equal(new PacketSession(1, FirstSessionUid), _tracker.Track(Packet(FirstSessionUid, frame: 2)));
    }

    [Fact]
    public void NewSessionIdStartsTheNextSession()
    {
        _tracker.Track(Packet(FirstSessionUid));

        Assert.Equal(new PacketSession(2, SecondSessionUid), _tracker.Track(Packet(SecondSessionUid)));
    }

    [Fact]
    public void ReturningToAnEarlierSessionIdStartsAnotherSession()
    {
        _tracker.Track(Packet(FirstSessionUid));
        _tracker.Track(Packet(SecondSessionUid));

        Assert.Equal(new PacketSession(3, FirstSessionUid), _tracker.Track(Packet(FirstSessionUid)));
    }

    [Theory]
    [MemberData(nameof(PacketsWithoutAReadableSessionId))]
    public void PacketWithoutAReadableSessionIdCarriesTheCurrentSession(byte[] packet)
    {
        _tracker.Track(Packet(FirstSessionUid));

        Assert.Equal(new PacketSession(1, FirstSessionUid), _tracker.Track(packet));
    }

    [Theory]
    [MemberData(nameof(PacketsWithoutAReadableSessionId))]
    public void PacketWithoutAReadableSessionIdBeforeAnySessionHasNone(byte[] packet) =>
        Assert.Equal(default, _tracker.Track(packet));

    public static TheoryData<byte[]> PacketsWithoutAReadableSessionId =>
    [
        .. new byte[][]
        {
            [0x01],
            SpecPacketBuilder.BuildHeader(new() { SessionUid = SecondSessionUid })[..^1],
            SpecPacketBuilder.BuildHeader(new() { PacketFormat = 2025, SessionUid = SecondSessionUid }),
        },
    ];

    private static byte[] Packet(ulong sessionUid, uint frame = 1) =>
        SpecPacketBuilder.BuildLapData(new() { SessionUid = sessionUid, FrameIdentifier = frame }, []);
}
