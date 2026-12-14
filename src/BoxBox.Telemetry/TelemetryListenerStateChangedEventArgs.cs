namespace BoxBox.Telemetry;

public sealed class TelemetryListenerStateChangedEventArgs(TelemetryListenerState state, Exception? error) : EventArgs
{
    public TelemetryListenerState State { get; } = state;

    public Exception? Error { get; } = error;
}
