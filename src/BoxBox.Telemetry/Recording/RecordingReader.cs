using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Recording;

internal sealed class RecordingReader : IDisposable
{
    private readonly Stream _telemetryFile;

    private readonly ZstandardStream _telemetry;

    private readonly Stream? _identityFile;

    private readonly ZstandardStream? _identity;

    private IdentityPatch? _nextIdentityPatch;

    private bool _hasReadEveryIdentityPatch;

    private RecordingReader(Stream telemetry, Stream? identity)
    {
        _telemetryFile = telemetry;
        _telemetry = new ZstandardStream(telemetry, CompressionMode.Decompress, leaveOpen: true);
        _identityFile = identity;
        _identity = identity is null ? null : new ZstandardStream(identity, CompressionMode.Decompress, leaveOpen: true);
        _hasReadEveryIdentityPatch = identity is null;
    }

    public bool HasIdentity => _identity is not null;

    public static RecordingReader Open(Stream telemetry, Stream? identity)
    {
        ArgumentNullException.ThrowIfNull(telemetry);

        try
        {
            RecordingFileHeader telemetryHeader = ReadHeader(telemetry, RecordingKind.Telemetry);

            if (identity is not null && ReadHeader(identity, RecordingKind.Identity).RecordingId != telemetryHeader.RecordingId)
            {
                throw new InvalidDataException("The identity file belongs to another recording");
            }

            return new RecordingReader(telemetry, identity);
        }
        catch
        {
            telemetry.Dispose();
            identity?.Dispose();
            throw;
        }
    }

    public async IAsyncEnumerable<RecordedPacket> ReadPacketsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (uint packetOrdinal = 0; await TryReadLayoutAsync<PacketRecordHeader>(_telemetryFile, _telemetry, cancellationToken) is PacketRecordHeader header; packetOrdinal++)
        {
            byte[] packet = new byte[header.PacketSizeBytes];

            if (!await TryReadExactlyAsync(_telemetryFile, _telemetry, packet, cancellationToken))
            {
                yield break;
            }

            await RestoreIdentityAsync(packetOrdinal, packet, cancellationToken);
            yield return new RecordedPacket(header.Elapsed, packet);
        }
    }

    public void Dispose()
    {
        try
        {
            _telemetry.Dispose();
            _identity?.Dispose();
        }
        finally
        {
            _telemetryFile.Dispose();
            _identityFile?.Dispose();
        }
    }

    private static RecordingFileHeader ReadHeader(Stream file, RecordingKind kind)
    {
        if (!file.CanSeek)
        {
            throw new ArgumentException("Replay reads a recording from a stream that can seek, so it can tell a recording that was cut off from a damaged one", nameof(file));
        }

        return RecordingFileHeader.ReadFrom(file, kind);
    }

    private static async ValueTask<T?> TryReadLayoutAsync<T>(Stream file, ZstandardStream decompressed, CancellationToken cancellationToken)
        where T : unmanaged
    {
        byte[] bytes = new byte[Unsafe.SizeOf<T>()];
        return await TryReadExactlyAsync(file, decompressed, bytes, cancellationToken) ? MemoryMarshal.Read<T>(bytes) : null;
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
        if (_nextIdentityPatch is null && !_hasReadEveryIdentityPatch)
        {
            _nextIdentityPatch = await TryReadIdentityPatchAsync(_identityFile!, _identity!, cancellationToken);
            _hasReadEveryIdentityPatch = _nextIdentityPatch is null;
        }

        return _nextIdentityPatch;
    }

    private static async ValueTask<IdentityPatch?> TryReadIdentityPatchAsync(Stream file, ZstandardStream decompressed, CancellationToken cancellationToken)
    {
        if (await TryReadLayoutAsync<IdentityPatchHeader>(file, decompressed, cancellationToken) is not IdentityPatchHeader header)
        {
            return null;
        }

        byte[] identity = new byte[header.IdentitySizeBytes];

        return await TryReadExactlyAsync(file, decompressed, identity, cancellationToken)
            ? new IdentityPatch(header.PacketOrdinal, header.Offset, identity)
            : null;
    }
}
