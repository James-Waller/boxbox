namespace BoxBox.Telemetry.Testing;

public sealed record ParticipantFields
{
    public byte AiControlled { get; init; } = 1;

    public ushort DriverId { get; init; }

    public ushort NetworkId { get; init; }

    public ushort TeamId { get; init; }

    public byte MyTeam { get; init; }

    public byte RaceNumber { get; init; } = 1;

    public byte Nationality { get; init; }

    public string Name { get; init; } = "";

    public byte YourTelemetry { get; init; } = 1;

    public byte ShowOnlineNames { get; init; }

    public ushort TechLevel { get; init; }

    public byte Platform { get; init; } = 255;

    public byte NumColours { get; init; }

    public IReadOnlyList<LiveryColourFields> LiveryColours { get; init; } = [];
}
