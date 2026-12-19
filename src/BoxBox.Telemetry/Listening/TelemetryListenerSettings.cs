using BoxBox.Telemetry.Formats;
using BoxBox.Telemetry.Receiving;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Listening;

internal sealed record TelemetryListenerSettings
{
    public const int DefaultBacklogCapacity = FastestPacketsPerSecond * BacklogSeconds;

    private const int FastestPacketsPerSecond = 1_000;

    private const int BacklogSeconds = 30;

    public IReadOnlyList<IFormatParser> Parsers { get; init; } = PacketFormats.CreateSupportedParsers();

    public int BacklogCapacity { get; init; } = DefaultBacklogCapacity;

    public int RecordingBacklogCapacity { get; init; } = DefaultBacklogCapacity;

    public TimeSpan RetryInterval { get; init; } = TimeSpan.FromSeconds(5);

    public TimeSpan RecordingIdleTimeout { get; init; } = TimeSpan.FromSeconds(30);

    public ReceiveDatagram Receive { get; init; } = static (socket, buffer) => buffer[..socket.Receive(buffer)];
}
