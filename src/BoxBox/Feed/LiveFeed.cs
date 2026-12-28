using BoxBox.Domain.Models;
using BoxBox.Live;
using BoxBox.Telemetry;

namespace BoxBox.Feed;

internal sealed class LiveFeed : BackgroundService
{
    private const int SnapshotsPerSecond = 30;

    public static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1d / SnapshotsPerSecond);

    public static readonly TimeSpan ReceivingTimeout = TimeSpan.FromSeconds(2);

    private readonly SessionStore _store;

    private readonly TelemetryListener _listener;

    private readonly TimeProvider _time;

    private readonly PeriodicTimer _timer;

    private LiveState _latest;

    private TaskCompletionSource<LiveState> _next = CreateNext();

    private Session? _builtFrom;

    private long _receivedCount;

    private long? _lastArrivalTimestamp;

    public LiveFeed(SessionStore store, TelemetryListener listener, TimeProvider time)
    {
        _store = store;
        _listener = listener;
        _time = time;
        _timer = new PeriodicTimer(TickInterval, time);
        _latest = Build(new LiveState(RunningOrderSnapshot.From(null), DriverList.From(null), ReadListenerStatus()));
    }

    public LiveState Latest => Volatile.Read(ref _latest);

    public LiveReader CreateReader() => new(this);

    public Task<LiveState> NextState => Volatile.Read(ref _next).Task;

    public override void Dispose()
    {
        _timer.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (await _timer.WaitForNextTickAsync(stoppingToken))
            {
                Publish(Build(Latest));
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private static TaskCompletionSource<LiveState> CreateNext() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private void Publish(LiveState state)
    {
        Volatile.Write(ref _latest, state);
        Interlocked.Exchange(ref _next, CreateNext()).SetResult(state);
    }

    private LiveState Build(LiveState previous)
    {
        Session? session = _store.Current;
        bool isSameSession = ReferenceEquals(session, _builtFrom);
        bool hasSameDrivers = isSameSession || HasSameDrivers(session, _builtFrom);
        _builtFrom = session;

        ListenerStatus listenerStatus = ReadListenerStatus();

        return new LiveState(
            isSameSession ? previous.Snapshot : RunningOrderSnapshot.From(session),
            hasSameDrivers ? previous.Drivers : DriverList.From(session),
            listenerStatus == previous.ListenerStatus ? previous.ListenerStatus : listenerStatus);
    }

    private static bool HasSameDrivers(Session? session, Session? other) =>
        session?.PlayerCarIndex == other?.PlayerCarIndex
        && (session?.Cars ?? []).Select(car => car.Driver).SequenceEqual((other?.Cars ?? []).Select(car => car.Driver));

    private ListenerStatus ReadListenerStatus() => new(_listener.State, _listener.Port, IsReceiving());

    private bool IsReceiving()
    {
        long receivedCount = _listener.Counts.Received;

        if (receivedCount != _receivedCount)
        {
            _receivedCount = receivedCount;
            _lastArrivalTimestamp = _time.GetTimestamp();
        }

        return _lastArrivalTimestamp is { } timestamp && _time.GetElapsedTime(timestamp) < ReceivingTimeout;
    }
}
