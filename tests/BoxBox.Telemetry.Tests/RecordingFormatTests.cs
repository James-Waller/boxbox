using System.Text;
using BoxBox.Telemetry.Recording;
using BoxBox.Telemetry.Testing;
using BoxBox.Telemetry.Tests.Support;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class RecordingFormatTests
{
    private const string FirstName = "Alex Testdriver";

    private const string SecondName = "Sam Placeholder";

    private static readonly HeaderFields s_header = new() { SessionUid = 0x0123_4567_89AB_CDEF };

    [Fact]
    public async Task PacketsAreReadBackByteForByteWithTheirArrivalTimesAsync()
    {
        ArrivedPacket[] packets =
        [
            new(TimeSpan.Zero, SpecPacketBuilder.BuildLapData(s_header, [new() { CarPosition = 3 }])),
            new(TimeSpan.FromMilliseconds(16.7), SpecPacketBuilder.BuildPacket(s_header with { PacketId = 6 }, 1448)),
            new(TimeSpan.FromMinutes(95), [0x01]),
            new(TimeSpan.FromMinutes(95), []),
        ];

        IReadOnlyList<RecordedPacket> read = await RecordingFiles.Write(Guid.NewGuid(), packets).ReadPacketsAsync();

        Assert.Equal(packets.Select(packet => packet.Elapsed), read.Select(packet => packet.Elapsed));
        Assert.Equal(packets.Select(packet => packet.Data), read.Select(packet => packet.Data.ToArray()));
    }

    [Theory]
    [MemberData(nameof(PacketsWithNames))]
    public async Task NamesAreKeptOutOfTheTelemetryFileAndRestoredFromTheIdentityFileAsync(byte[] packet)
    {
        RecordingFiles files = RecordingFiles.Write(packet);

        byte[] telemetry = files.DecompressTelemetry();

        Assert.Equal(-1, telemetry.AsSpan().IndexOf(Encoding.UTF8.GetBytes(FirstName)));
        Assert.Equal(-1, telemetry.AsSpan().IndexOf(Encoding.UTF8.GetBytes(SecondName)));
        Assert.Equal(packet, Assert.Single(await files.ReadPacketDataAsync()));
    }

    [Theory]
    [MemberData(nameof(PacketsWithNames))]
    public async Task WithoutTheIdentityFileNamesAreEmptyAndEverythingElseIsKeptAsync(byte[] packet)
    {
        byte[] read = Assert.Single(await RecordingFiles.Write(packet).ReadPacketDataAsync(withIdentity: false));

        byte[] expected = [.. packet];
        ClearText(expected, FirstName);
        ClearText(expected, SecondName);
        Assert.Equal(expected, read);
    }

    [Fact]
    public async Task ParticipantsOfTheWrongSizeHaveEverythingAfterTheirHeaderKeptInTheIdentityFileAsync()
    {
        byte[] wrongSize = SpecPacketBuilder.BuildParticipants(s_header, 1, [new() { Name = FirstName }])[..^1];
        RecordingFiles files = RecordingFiles.Write(wrongSize);

        byte[] withoutIdentity = Assert.Single(await files.ReadPacketDataAsync(withIdentity: false));

        Assert.Equal(wrongSize[..SpecPacketBuilder.HeaderSizeBytesFromSpecFieldTable], withoutIdentity[..SpecPacketBuilder.HeaderSizeBytesFromSpecFieldTable]);
        Assert.All(withoutIdentity[SpecPacketBuilder.HeaderSizeBytesFromSpecFieldTable..], value => Assert.Equal(0, value));
        Assert.Equal(wrongSize, Assert.Single(await files.ReadPacketDataAsync()));
    }

    [Fact]
    public void IdentityFileFromAnotherRecordingIsRefused()
    {
        byte[] packet = SpecPacketBuilder.BuildParticipants(s_header, 1, [new() { Name = FirstName }]);
        RecordingFiles recording = RecordingFiles.Write(Guid.NewGuid(), [new(TimeSpan.Zero, packet)]);
        RecordingFiles other = RecordingFiles.Write(Guid.NewGuid(), [new(TimeSpan.Zero, packet)]);
        using MemoryStream telemetry = new(recording.Telemetry);
        using MemoryStream identity = new(other.Identity);

        InvalidDataException refusal = Assert.Throws<InvalidDataException>(() => RecordingReader.Open(telemetry, identity));

        Assert.Contains("another recording", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void IdentityFileInPlaceOfTheTelemetryFileIsRefused()
    {
        RecordingFiles files = RecordingFiles.Write(SpecPacketBuilder.BuildHeader(s_header));
        using MemoryStream identity = new(files.Identity);

        Assert.Throws<InvalidDataException>(() => RecordingReader.Open(identity, null));
    }

    [Fact]
    public void FileThatIsNotARecordingIsRefused()
    {
        using MemoryStream notARecording = new("PK\u0003\u0004 not a recording"u8.ToArray());

        Assert.Throws<InvalidDataException>(() => RecordingReader.Open(notARecording, null));
    }

    [Fact]
    public void RecordingInANewerFormatVersionIsRefused()
    {
        byte[] telemetry = RecordingFiles.Write(SpecPacketBuilder.BuildHeader(s_header)).Telemetry;
        telemetry[4] = RecordingFileHeader.CurrentFormatVersion + 1;
        using MemoryStream newer = new(telemetry);

        InvalidDataException refusal = Assert.Throws<InvalidDataException>(() => RecordingReader.Open(newer, null));

        Assert.Contains("format version 2", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void StreamThatCannotSeekIsRefused()
    {
        using NonSeekableStream telemetry = new(RecordingFiles.Write(SpecPacketBuilder.BuildHeader(s_header)).Telemetry);

        Assert.Throws<ArgumentException>(() => RecordingReader.Open(telemetry, null));
    }

    [Fact]
    public void RecordLayoutsAreTheSizesOfFormatVersionOne()
    {
        Assert.Equal(23, RecordingFileHeader.SizeBytes);
        Assert.Equal(10, PacketRecordHeader.SizeBytes);
        Assert.Equal(8, IdentityPatchHeader.SizeBytes);
    }

    [Fact]
    public void RefusedRecordingClosesTheStreamsItWasGiven()
    {
        RecordingFiles recording = RecordingFiles.Write(SpecPacketBuilder.BuildHeader(s_header));
        MemoryStream telemetry = new(recording.Telemetry);
        MemoryStream identity = new(RecordingFiles.Write(SpecPacketBuilder.BuildHeader(s_header)).Identity);

        Assert.Throws<InvalidDataException>(() => RecordingReader.Open(telemetry, identity));

        Assert.False(telemetry.CanRead);
        Assert.False(identity.CanRead);
    }

    [Fact]
    public void ClosingTheReaderClosesTheStreamsItWasGiven()
    {
        RecordingFiles recording = RecordingFiles.Write(SpecPacketBuilder.BuildHeader(s_header));
        MemoryStream telemetry = new(recording.Telemetry);
        MemoryStream identity = new(recording.Identity);

        RecordingReader.Open(telemetry, identity).Dispose();

        Assert.False(telemetry.CanRead);
        Assert.False(identity.CanRead);
    }

    [Fact]
    public void RecordingInAFolderGetsBothFiles()
    {
        string folder = Directory.CreateTempSubdirectory("boxbox-recording-").FullName;

        try
        {
            RecordingStreams streams = RecordingStreams.Create(folder);
            streams.Telemetry.Dispose();
            streams.Identity.Dispose();

            Assert.Equal(
                [RecordingFileNames.Identity, RecordingFileNames.Telemetry],
                Directory.GetFiles(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task RecordingCutOffAfterAFlushReadsEveryFlushedPacketAsync()
    {
        byte[][] flushed = [.. Enumerable.Range(0, 50).Select(frame => SpecPacketBuilder.BuildPacket(s_header with { FrameIdentifier = (uint)frame }, 1399))];
        using MemoryStream telemetry = new();
        using MemoryStream identity = new();
        using RecordingWriter writer = RecordingWriter.Open(new RecordingStreams(telemetry, identity), Guid.NewGuid());

        foreach (byte[] packet in flushed)
        {
            writer.Write(TimeSpan.Zero, packet, []);
        }

        writer.Flush();
        long flushedLength = telemetry.Length;
        writer.Write(TimeSpan.Zero, SpecPacketBuilder.BuildPacket(s_header with { FrameIdentifier = 99 }, 1399), []);
        byte[] written = telemetry.ToArray();

        foreach (long cutAt in (long[])[flushedLength, flushedLength + ((written.Length - flushedLength) / 2), written.Length])
        {
            RecordingFiles cutOff = new(written[..(int)cutAt], identity.ToArray());

            Assert.Equal(flushed, await cutOff.ReadPacketDataAsync());
        }
    }

    [Fact]
    public async Task RecordingDamagedPartWayThroughIsReportedRatherThanReadAsCutOffAsync()
    {
        Random random = new(24);
        byte[][] packets = [.. Enumerable.Range(0, 2_000).Select(_ => RandomBytes(random, 1399))];
        RecordingFiles files = RecordingFiles.Write(packets);
        byte[] damaged = [.. files.Telemetry];
        damaged[24] ^= 0xFF;

        await Assert.ThrowsAsync<InvalidDataException>(() => (files with { Telemetry = damaged }).ReadPacketsAsync());
    }

    public static TheoryData<byte[]> PacketsWithNames =>
    [
        .. new byte[][]
        {
            SpecPacketBuilder.BuildParticipants(s_header, 2, [new() { Name = FirstName, TeamId = 3 }, new() { Name = SecondName, TeamId = 8 }]),
            SpecPacketBuilder.BuildLobbyInfo(s_header, 2, [new() { Name = FirstName, TeamId = 3 }, new() { Name = SecondName, TeamId = 8 }]),
        },
    ];

    private static void ClearText(byte[] packet, string text)
    {
        byte[] encoded = Encoding.UTF8.GetBytes(text);
        packet.AsSpan(packet.AsSpan().IndexOf(encoded), encoded.Length).Clear();
    }

    private static byte[] RandomBytes(Random random, int length)
    {
        byte[] bytes = new byte[length];
        random.NextBytes(bytes);
        return bytes;
    }

    private sealed class NonSeekableStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override bool CanSeek => false;
    }
}
