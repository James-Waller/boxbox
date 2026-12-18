using System.Buffers;
using System.Buffers.Binary;
using System.IO.Compression;

namespace BoxBox.Telemetry.Recording;

internal sealed class RecordingWriter : IDisposable
{
    private readonly Stream _telemetryFile;

    private readonly Stream _identityFile;

    private readonly ZstandardStream _telemetry;

    private readonly ZstandardStream _identity;

    private uint _packetOrdinal;

    public RecordingWriter(RecordingStreams streams, Guid recordingId)
    {
        _telemetryFile = streams.Telemetry;
        _identityFile = streams.Identity;

        try
        {
            _telemetry = StartCompressing(_telemetryFile, new(RecordingKind.Telemetry, recordingId));
            _identity = StartCompressing(_identityFile, new(RecordingKind.Identity, recordingId));
        }
        catch
        {
            _telemetry?.Dispose();
            _telemetryFile.Dispose();
            _identityFile.Dispose();
            throw;
        }
    }

    public void Write(TimeSpan elapsed, ReadOnlySpan<byte> packet, ReadOnlySpan<Range> identityRanges)
    {
        Span<byte> fields = stackalloc byte[RecordFields.PacketSizeBytes];
        BinaryPrimitives.WriteInt64LittleEndian(fields, elapsed.Ticks);
        BinaryPrimitives.WriteUInt16LittleEndian(fields[sizeof(long)..], checked((ushort)packet.Length));
        _telemetry.Write(fields);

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

    private static ZstandardStream StartCompressing(Stream file, RecordingHeader header)
    {
        header.WriteTo(file);
        return new ZstandardStream(file, CompressionMode.Compress, leaveOpen: true);
    }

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
                    WriteIdentityPatch(offset, identity);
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

    private void WriteIdentityPatch(int offset, ReadOnlySpan<byte> identity)
    {
        Span<byte> fields = stackalloc byte[RecordFields.IdentityPatchSizeBytes];
        BinaryPrimitives.WriteUInt32LittleEndian(fields, _packetOrdinal);
        BinaryPrimitives.WriteUInt16LittleEndian(fields[sizeof(uint)..], checked((ushort)offset));
        BinaryPrimitives.WriteUInt16LittleEndian(fields[(sizeof(uint) + sizeof(ushort))..], checked((ushort)identity.Length));
        _identity.Write(fields);
        _identity.Write(identity);
    }
}
