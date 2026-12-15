using System.Buffers.Binary;

namespace BoxBox.Telemetry.Tests.Support;

internal static class SpecPacketBuilder
{
    public const int HeaderSizeBytesFromSpecFieldTable =
        sizeof(ushort) + (5 * sizeof(byte)) + sizeof(ulong) + sizeof(float) + (2 * sizeof(uint)) + (2 * sizeof(byte));

    public static byte[] BuildHeader(HeaderFields header) => BuildPacket(header, HeaderSizeBytesFromSpecFieldTable);

    public static byte[] BuildPacket(HeaderFields header, int packetSizeBytes)
    {
        byte[] packet = new byte[packetSizeBytes];
        int headerEnd = WriteHeader(packet, header);

        for (int index = headerEnd; index < packet.Length; index++)
        {
            packet[index] = (byte)(index + header.FrameIdentifier);
        }

        return packet;
    }

    public static int WriteHeader(Span<byte> destination, HeaderFields header)
    {
        int offset = 0;

        BinaryPrimitives.WriteUInt16LittleEndian(destination[offset..], header.PacketFormat);
        offset += sizeof(ushort);
        destination[offset++] = header.GameYear;
        destination[offset++] = header.GameMajorVersion;
        destination[offset++] = header.GameMinorVersion;
        destination[offset++] = header.PacketVersion;
        destination[offset++] = header.PacketId;
        BinaryPrimitives.WriteUInt64LittleEndian(destination[offset..], header.SessionUid);
        offset += sizeof(ulong);
        BinaryPrimitives.WriteSingleLittleEndian(destination[offset..], header.SessionTime);
        offset += sizeof(float);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[offset..], header.FrameIdentifier);
        offset += sizeof(uint);
        BinaryPrimitives.WriteUInt32LittleEndian(destination[offset..], header.OverallFrameIdentifier);
        offset += sizeof(uint);
        destination[offset++] = header.PlayerCarIndex;
        destination[offset++] = header.SecondaryPlayerCarIndex;

        return offset;
    }
}
