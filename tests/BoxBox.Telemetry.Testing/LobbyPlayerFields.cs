namespace BoxBox.Telemetry.Testing;

public sealed record LobbyPlayerFields
{
    public byte AiControlled { get; init; }

    public ushort TeamId { get; init; } = 65535;

    public byte Nationality { get; init; }

    public byte Platform { get; init; } = 255;

    public string Name { get; init; } = "";

    public byte CarNumber { get; init; }

    public byte YourTelemetry { get; init; } = 1;

    public byte ShowOnlineNames { get; init; } = 1;

    public ushort TechLevel { get; init; }

    public byte ReadyStatus { get; init; }
}
