using System.Runtime.InteropServices;

namespace BoxBox.Telemetry.Formats.Format2026;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal readonly struct ParticipantData
{
    public readonly byte AiControlled;
    public readonly ushort DriverId;
    public readonly ushort NetworkId;
    public readonly ushort TeamId;
    public readonly byte MyTeam;
    public readonly byte RaceNumber;
    public readonly byte Nationality;
    public readonly ParticipantName Name;
    public readonly byte YourTelemetry;
    public readonly byte ShowOnlineNames;
    public readonly ushort TechLevel;
    public readonly byte Platform;
    public readonly byte NumColours;
    public readonly LiveryColours LiveryColours;
}
