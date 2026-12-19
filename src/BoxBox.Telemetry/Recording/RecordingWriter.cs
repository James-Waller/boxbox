using System.Buffers;
using System.IO.Compression;
using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Recording;

internal sealed class RecordingWriter : IDisposable
{
    private readonly Stream _telemetryFile;

    private readonly Stream _identityFile;

    private readonly ZstandardStream _telemetry;

    private readonly ZstandardStream _identity;

    private uint _packetOrdinal;

    private RecordingWriter(RecordingStreams streams)
    {
        _telemetryFile = streams.Telemetry;
        _identityFile = streams.Identity;
        _telemetry = new ZstandardStream(_telemetryFile, CompressionMode.Compress, leaveOpen: true);
        _identity = new ZstandardStream(_identityFile, CompressionMode.Compress, leaveOpen: true);
    }

    public static RecordingWriter Open(RecordingStreams streams, Guid recordingId)
    {
        ArgumentNullException.ThrowIfNull(streams);

        try
        {
            new RecordingFileHeader(RecordingKind.Telemetry, recordingId).WriteTo(streams.Telemetry);
            new RecordingFileHeader(RecordingKind.Identity, recordingId).WriteTo(streams.Identity);
            return new RecordingWriter(streams);
        }
        catch
        {
            streams.Telemetry.Dispose();
            streams.Identity.Dispose();
            throw;
        }
    }

    public void Write(TimeSpan elapsed, ReadOnlySpan<byte> packet, ReadOnlySpan<Range> identityRanges)
    {
        WriteLayout(_telemetry, new PacketRecordHeader(elapsed, packet.Length));

        if (identityRanges.IsEmpty)
        {
            _telemetry.Write(packet);
        }
        else
        {
            WriteWithIdentityWithheld(packet, identityRanges);
        }

        _packetOrdinal++;
    }

    public void Flush()
    {
        _telemetry.Flush();
        _identity.Flush();
        _telemetryFile.Flush();
        _identityFile.Flush();
    }

    public void Dispose()
    {
        try
        {
            _telemetry.Dispose();
            _identity.Dispose();
        }
        finally
        {
            _telemetryFile.Dispose();
            _identityFile.Dispose();
        }
    }

    private static void WriteLayout<T>(Stream stream, in T layout)
        where T : unmanaged =>
        stream.Write(MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in layout)));

    private void WriteWithIdentityWithheld(ReadOnlySpan<byte> packet, ReadOnlySpan<Range> identityRanges)
    {
        byte[] rented = ArrayPool<byte>.Shared.Rent(packet.Length);

        try
        {
            Span<byte> withheld = rented.AsSpan(0, packet.Length);
            packet.CopyTo(withheld);

            foreach (Range range in identityRanges)
            {
                (int offset, int length) = range.GetOffsetAndLength(packet.Length);
                ReadOnlySpan<byte> identity = packet.Slice(offset, length);

                if (identity.ContainsAnyExcept((byte)0))
                {
                    WriteLayout(_identity, new IdentityPatchHeader(_packetOrdinal, offset, identity.Length));
                    _identity.Write(identity);
                    withheld.Slice(offset, length).Clear();
                }
            }

            _telemetry.Write(withheld);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }
}
