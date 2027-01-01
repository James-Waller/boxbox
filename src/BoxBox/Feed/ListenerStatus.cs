using BoxBox.Telemetry;

namespace BoxBox.Feed;

internal sealed record ListenerStatus(TelemetryListenerState ListenerState, int Port, bool IsReceiving);
