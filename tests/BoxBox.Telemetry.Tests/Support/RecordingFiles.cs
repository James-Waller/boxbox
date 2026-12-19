using System.IO.Compression;
using BoxBox.Telemetry.Formats.Format2026;
using BoxBox.Telemetry.Recording;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed record RecordingFiles(byte[] Telemetry, byte[] Identity)
{
    private static readonly Format2026Parser s_parser = new();

    public static RecordingFiles Write(params IReadOnlyList<byte[]> packets) =>
        Write(Guid.NewGuid(), [.. packets.Select((packet, index) => new ArrivedPacket(TimeSpan.FromMilliseconds(index), packet))]);

    public static RecordingFiles Write(Guid recordingId, IReadOnlyList<ArrivedPacket> packets)
    {
        using MemoryStream telemetry = new();
        using MemoryStream identity = new();

        using (RecordingWriter writer = RecordingWriter.Open(new RecordingStreams(telemetry, identity), recordingId))
        {
            foreach (ArrivedPacket packet in packets)
            {
                writer.Write(packet.Elapsed, packet.Data, packet.Data.Length < s_parser.HeaderSizeBytes ? [] : s_parser.FindIdentityRanges(packet.Data));
            }
        }

        return new(telemetry.ToArray(), identity.ToArray());
    }

    public async Task<IReadOnlyList<RecordedPacket>> ReadPacketsAsync(bool withIdentity = true)
    {
        using MemoryStream telemetry = new(Telemetry);
        using MemoryStream? identity = withIdentity ? new(Identity) : null;
        using RecordingReader reader = RecordingReader.Open(telemetry, identity);

        return await reader.ReadPacketsAsync(CancellationToken.None).ToListAsync();
    }

    public async Task<IReadOnlyList<byte[]>> ReadPacketDataAsync(bool withIdentity = true) =>
        [.. (await ReadPacketsAsync(withIdentity)).Select(packet => packet.Data.ToArray())];

    public byte[] DecompressTelemetry()
    {
        using MemoryStream telemetry = new(Telemetry);
        RecordingFileHeader.ReadFrom(telemetry, RecordingKind.Telemetry);
        using ZstandardStream decompressed = new(telemetry, CompressionMode.Decompress);
        using MemoryStream body = new();
        decompressed.CopyTo(body);
        return body.ToArray();
    }
}
