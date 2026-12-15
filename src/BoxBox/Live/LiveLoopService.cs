using BoxBox.Telemetry;

namespace BoxBox.Live;

internal sealed partial class LiveLoopService : BackgroundService
{
    private readonly TelemetryListener _listener;

    private readonly ILogger<LiveLoopService> _logger;

    public LiveLoopService(TelemetryListener listener, ILogger<LiveLoopService> logger)
    {
        _listener = listener;
        _logger = logger;
        _listener.StateChanged += LogStateChange;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => _listener.RunAsync(stoppingToken);

    private void LogStateChange(object? sender, TelemetryListenerStateChangedEventArgs change)
    {
        switch (change.State)
        {
            case TelemetryListenerState.Listening:
                LogListening(_logger, _listener.Port);
                break;
            case TelemetryListenerState.PortBusy:
                LogPortBusy(_logger, _listener.Port);
                break;
            case TelemetryListenerState.Reopening:
                LogReopening(_logger, change.Error, _listener.Port);
                break;
            case TelemetryListenerState.Starting:
            case TelemetryListenerState.Stopped:
                break;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Listening for the game's telemetry on UDP port {Port}")]
    private static partial void LogListening(ILogger logger, int port);

    [LoggerMessage(Level = LogLevel.Warning, Message = "UDP port {Port} is in use by another app, so BoxBox can't hear the game. Trying again until it's free")]
    private static partial void LogPortBusy(ILogger logger, int port);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Receiving the game's telemetry on UDP port {Port} failed, so BoxBox is reopening the port")]
    private static partial void LogReopening(ILogger logger, Exception? exception, int port);
}
