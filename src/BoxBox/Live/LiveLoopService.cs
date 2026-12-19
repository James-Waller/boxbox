using BoxBox.Domain.Changes;
using BoxBox.Telemetry;

namespace BoxBox.Live;

internal sealed partial class LiveLoopService : BackgroundService
{
    private readonly TelemetryListener _listener;

    private readonly SessionStore _store;

    private readonly FailureLog _failureLog;

    private readonly ILogger<LiveLoopService> _logger;

    private long _applyFailedCount;

    public LiveLoopService(TelemetryListener listener, SessionStore store, FailureLog failureLog, ILogger<LiveLoopService> logger)
    {
        _listener = listener;
        _store = store;
        _failureLog = failureLog;
        _logger = logger;
        _listener.StateChanged += LogStateChange;
        _listener.ReadFailed += (_, failure) => _failureLog.LogReadFailure(failure, _store.Current?.SessionId);
    }

    public long ApplyFailedCount => Interlocked.Read(ref _applyFailedCount);

    internal async Task ApplyChangesAsync(IAsyncEnumerable<SessionChange> changes)
    {
        await foreach (SessionChange change in changes)
        {
            try
            {
                _store.Apply(change);
            }
            catch (Exception exception)
            {
                Interlocked.Increment(ref _applyFailedCount);
                _failureLog.LogApplyFailure(change, exception, _store.Current?.SessionId);
            }
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await ApplyChangesAsync(_listener.ReadChangesAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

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
