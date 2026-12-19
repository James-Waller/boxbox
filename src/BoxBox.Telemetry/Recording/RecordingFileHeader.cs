using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Recording;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly struct RecordingFileHeader(RecordingKind kind, Guid recordingId)
{
    public const ushort CurrentFormatVersion = 1;

    public readonly uint Magic = s_magic;
    public readonly ushort FormatVersion = CurrentFormatVersion;
    public readonly RecordingKind Kind = kind;
    public readonly Guid RecordingId = recordingId;

    private static readonly uint s_magic = BinaryPrimitives.ReadUInt32LittleEndian("BBRC"u8);

    public static int SizeBytes => Unsafe.SizeOf<RecordingFileHeader>();

    public static RecordingFileHeader ReadFrom(Stream stream, RecordingKind expectedKind)
    {
        Span<byte> bytes = stackalloc byte[SizeBytes];

        if (stream.ReadAtLeast(bytes, SizeBytes, throwOnEndOfStream: false) < SizeBytes)
        {
            throw new InvalidDataException("This isn't a BoxBox recording");
        }

        RecordingFileHeader header = MemoryMarshal.Read<RecordingFileHeader>(bytes);

        if (header.Magic != s_magic)
        {
            throw new InvalidDataException("This isn't a BoxBox recording");
        }

        if (header.FormatVersion != CurrentFormatVersion)
        {
            throw new InvalidDataException($"This recording is in format version {header.FormatVersion}, and this version of BoxBox reads version {CurrentFormatVersion}");
        }

        if (header.Kind != expectedKind)
        {
            throw new InvalidDataException($"This is a recording's {header.Kind} file, not its {expectedKind} file");
        }

        return header;
    }

    public void WriteTo(Stream stream) => stream.Write(MemoryMarshal.AsBytes(new ReadOnlySpan<RecordingFileHeader>(in this)));
}
