using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.CompilerServices;

namespace BoxBox.Telemetry.Recording;

internal sealed class RecordingReader : IDisposable
{
    private readonly Stream _telemetryFile;

    private readonly ZstandardStream _telemetry;

    private readonly Stream? _identityFile;

    private readonly ZstandardStream? _identity;

    private IdentityPatch? _nextIdentityPatch;

    private bool _hasReadEveryIdentityPatch;

    public RecordingReader(Stream telemetry, Stream? identity)
    {
        RecordingHeader telemetryHeader = ReadHeader(telemetry, RecordingKind.Telemetry);

        if (identity is not null && ReadHeader(identity, RecordingKind.Identity).RecordingId != telemetryHeader.RecordingId)
        {
            throw new InvalidDataException("The identity file belongs to another recording");
        }

        _telemetryFile = telemetry;
        _telemetry = new ZstandardStream(telemetry, CompressionMode.Decompress, leaveOpen: true);
        _identityFile = identity;
        _identity = identity is null ? null : new ZstandardStream(identity, CompressionMode.Decompress, leaveOpen: true);
        _hasReadEveryIdentityPatch = identity is null;
    }

    public async IAsyncEnumerable<RecordedPacket> ReadPacketsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        byte[] fields = new byte[RecordFields.PacketSizeBytes];

        for (uint packetOrdinal = 0; await TryReadExactlyAsync(_telemetryFile, _telemetry, fields, cancellationToken); packetOrdinal++)
        {
            TimeSpan elapsed = TimeSpan.FromTicks(BinaryPrimitives.ReadInt64LittleEndian(fields));
            byte[] packet = new byte[BinaryPrimitives.ReadUInt16LittleEndian(fields.AsSpan(sizeof(long)))];

            if (!await TryReadExactlyAsync(_telemetryFile, _telemetry, packet, cancellationToken))
            {
                yield break;
            }

            await RestoreIdentityAsync(packetOrdinal, packet, cancellationToken);
            yield return new RecordedPacket(elapsed, packet);
        }
    }

    public void Dispose()
    {
        _telemetry.Dispose();
        _identity?.Dispose();
    }

    private static RecordingHeader ReadHeader(Stream file, RecordingKind kind)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (!file.CanSeek)
        {
            throw new ArgumentException("Replay reads a recording from a stream that can seek, so it can tell a recording that was cut off from a damaged one", nameof(file));
        }

        return RecordingHeader.ReadFrom(file, kind);
    }

    private static async ValueTask<bool> TryReadExactlyAsync(Stream file, ZstandardStream decompressed, Memory<byte> buffer, CancellationToken cancellationToken)
    {
        try
        {
            return await decompressed.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken) == buffer.Length;
        }
        catch (InvalidDataException) when (file.Position == file.Length)
        {
            return false;
        }
    }

    private async ValueTask RestoreIdentityAsync(uint packetOrdinal, byte[] packet, CancellationToken cancellationToken)
    {
        while (await TryPeekIdentityPatchAsync(cancellationToken) is IdentityPatch patch && patch.PacketOrdinal <= packetOrdinal)
        {
            _nextIdentityPatch = null;

            if (patch.PacketOrdinal < packetOrdinal)
            {
                continue;
            }

            if (patch.Offset + patch.Data.Length > packet.Length)
            {
                throw new InvalidDataException($"The identity file has bytes beyond the end of packet {packetOrdinal}");
            }

            patch.Data.CopyTo(packet.AsSpan(patch.Offset));
        }
    }

    private async ValueTask<IdentityPatch?> TryPeekIdentityPatchAsync(CancellationToken cancellationToken)
    {
        if (_nextIdentityPatch is not null || _hasReadEveryIdentityPatch)
        {
            return _nextIdentityPatch;
        }

        byte[] fields = new byte[RecordFields.IdentityPatchSizeBytes];

        if (await TryReadExactlyAsync(_identityFile!, _identity!, fields, cancellationToken))
        {
            byte[] data = new byte[BinaryPrimitives.ReadUInt16LittleEndian(fields.AsSpan(sizeof(uint) + sizeof(ushort)))];

            if (await TryReadExactlyAsync(_identityFile!, _identity!, data, cancellationToken))
            {
                _nextIdentityPatch = new IdentityPatch(
                    BinaryPrimitives.ReadUInt32LittleEndian(fields),
                    BinaryPrimitives.ReadUInt16LittleEndian(fields.AsSpan(sizeof(uint))),
                    data);
                return _nextIdentityPatch;
            }
        }

        _hasReadEveryIdentityPatch = true;
        return null;
    }
}
