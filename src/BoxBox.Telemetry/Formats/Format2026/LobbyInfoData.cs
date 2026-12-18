using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly struct LobbyInfoData
{
    public readonly byte AiControlled;
    public readonly ushort TeamId;
    public readonly byte Nationality;
    public readonly byte Platform;
    public readonly ParticipantName Name;
    public readonly byte CarNumber;
    public readonly byte YourTelemetry;
    public readonly byte ShowOnlineNames;
    public readonly ushort TechLevel;
    public readonly byte ReadyStatus;
}
