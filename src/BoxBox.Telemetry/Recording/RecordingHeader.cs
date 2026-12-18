using System.Buffers.Binary;

namespace BoxBox.Telemetry.Recording;

internal readonly record struct RecordingHeader(RecordingKind Kind, Guid RecordingId)
{
    public const ushort CurrentFormatVersion = 1;

    private const int MagicSizeBytes = 4;

    private const int RecordingIdSizeBytes = 16;

    private const int SizeBytes = MagicSizeBytes + sizeof(ushort) + sizeof(RecordingKind) + RecordingIdSizeBytes;

    private const int KindOffset = MagicSizeBytes + sizeof(ushort);

    private const int RecordingIdOffset = KindOffset + sizeof(RecordingKind);

    private static ReadOnlySpan<byte> Magic => "BBRC"u8;

    public static RecordingHeader ReadFrom(Stream stream, RecordingKind expectedKind)
    {
        Span<byte> header = stackalloc byte[SizeBytes];

        if (stream.ReadAtLeast(header, SizeBytes, throwOnEndOfStream: false) < SizeBytes || !header[..MagicSizeBytes].SequenceEqual(Magic))
        {
            throw new InvalidDataException("This isn't a BoxBox recording");
        }

        ushort formatVersion = BinaryPrimitives.ReadUInt16LittleEndian(header[MagicSizeBytes..]);

        if (formatVersion != CurrentFormatVersion)
        {
            throw new InvalidDataException($"This recording is in format version {formatVersion}, and this version of BoxBox reads version {CurrentFormatVersion}");
        }

        RecordingKind kind = (RecordingKind)header[KindOffset];

        if (kind != expectedKind)
        {
            throw new InvalidDataException($"This is a recording's {kind} file, not its {expectedKind} file");
        }

        return new(kind, new Guid(header[RecordingIdOffset..]));
    }

    public void WriteTo(Stream stream)
    {
        Span<byte> header = stackalloc byte[SizeBytes];
        Magic.CopyTo(header);
        BinaryPrimitives.WriteUInt16LittleEndian(header[MagicSizeBytes..], CurrentFormatVersion);
        header[KindOffset] = (byte)Kind;
        RecordingId.ToByteArray().CopyTo(header[RecordingIdOffset..]);
        stream.Write(header);
    }
}
