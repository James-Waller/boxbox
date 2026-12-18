namespace BoxBox.Telemetry.Recording;

internal readonly record struct IdentityPatch(uint PacketOrdinal, ushort Offset, byte[] Data);
