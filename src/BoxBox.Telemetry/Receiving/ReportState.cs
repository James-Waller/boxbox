namespace BoxBox.Telemetry.Receiving;

internal delegate void ReportState(TelemetryListenerState state, int port, Exception? error);
