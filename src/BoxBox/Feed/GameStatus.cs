using BoxBox.Telemetry;

namespace BoxBox.Feed;

internal sealed record GameStatus(TelemetryListenerState ListenerState, int Port, bool IsReceiving);
