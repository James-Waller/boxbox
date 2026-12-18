namespace BoxBox.Telemetry.Recording;

internal static class RecordFields
{
    public const int PacketSizeBytes = sizeof(long) + sizeof(ushort);

    public const int IdentityPatchSizeBytes = sizeof(uint) + sizeof(ushort) + sizeof(ushort);
}
