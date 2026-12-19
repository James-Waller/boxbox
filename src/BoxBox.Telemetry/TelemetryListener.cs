using System.Net;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using BoxBox.Domain.Changes;
using BoxBox.Telemetry.Listening;
using BoxBox.Telemetry.Receiving;
using BoxBox.Telemetry.Recording;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry;

public sealed class TelemetryListener : IAsyncDisposable
{
    private readonly Channel<ReceivedPacket> _livePackets;

    private readonly PacketReceiver _receiver;

    private readonly SessionRecorder _recorder;

    private readonly PacketRouter _router;

    private readonly Lazy<Task> _stopping;

    private long _droppedCount;

    private int _hasStarted;

    private int _isReadingChanges;

    private volatile int _state = (int)TelemetryListenerState.Starting;

    private volatile int _port;

    public TelemetryListener(TelemetryListenerOptions options, CreateRecordingFolder createRecordingFolder)
        : this(options, OpenInNewFolders(createRecordingFolder), new TelemetryListenerSettings())
    {
    }

    internal TelemetryListener(TelemetryListenerOptions options, OpenRecording openRecording, TelemetryListenerSettings settings)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(openRecording);
        ArgumentNullException.ThrowIfNull(settings);

        ParserLookup parsers = new(settings.Parsers);
        IPEndPoint endpoint = new(options.ListenOnNetwork ? IPAddress.Any : IPAddress.Loopback, options.Port);
        _port = options.Port;
        _livePackets = Channel.CreateBounded<ReceivedPacket>(
            new BoundedChannelOptions(settings.BacklogCapacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = true,
            },
            _ => Interlocked.Increment(ref _droppedCount));
        _router = new PacketRouter(parsers, RaiseReadFailed);
        _recorder = new SessionRecorder(openRecording, parsers, settings);
        _receiver = new PacketReceiver(endpoint, parsers, _livePackets.Writer, _recorder.Packets, settings, Report);
        _stopping = new Lazy<Task>(StopAsync);
    }

    public event EventHandler<TelemetryListenerStateChangedEventArgs>? StateChanged;

    public event EventHandler<ReadFailedEventArgs>? ReadFailed;

    public TelemetryListenerState State => (TelemetryListenerState)_state;

    public int Port => _port;

    public TelemetryCounts Counts =>
        new(
            _receiver.ReceivedCount,
            Interlocked.Read(ref _droppedCount),
            _router.ParsedCount,
            _router.GetFailureCount(ReadFailure.UnsupportedFormat),
            _router.GetFailureCount(ReadFailure.TooShort),
            _router.GetFailureCount(ReadFailure.WrongSize),
            _router.GetFailureCount(ReadFailure.UnknownValue),
            _router.GetFailureCount(ReadFailure.ParserError),
            _recorder.DroppedCount,
            _recorder.FailedCount);

    public void Start()
    {
        if (!BitConverter.IsLittleEndian)
        {
            throw new PlatformNotSupportedException("BoxBox reads the game's little-endian packets directly, so it can't run on a big-endian machine");
        }

        ObjectDisposedException.ThrowIf(_stopping.IsValueCreated, this);

        if (Interlocked.Exchange(ref _hasStarted, 1) == 1)
        {
            throw new InvalidOperationException("The listener has already started");
        }

        _recorder.Start();
        _receiver.Start();
    }

    public async IAsyncEnumerable<SessionChange> ReadChangesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _isReadingChanges, 1) == 1)
        {
            throw new InvalidOperationException("The listener's changes are already being read");
        }

        try
        {
            await foreach (SessionChange change in _router.RouteAllAsync(_livePackets.Reader.ReadAllAsync(cancellationToken)))
            {
                yield return change;
            }
        }
        finally
        {
            Volatile.Write(ref _isReadingChanges, 0);
        }
    }

    public ValueTask DisposeAsync() => new(_stopping.Value);

    private static OpenRecording OpenInNewFolders(CreateRecordingFolder createRecordingFolder)
    {
        ArgumentNullException.ThrowIfNull(createRecordingFolder);
        return () => RecordingStreams.Create(createRecordingFolder());
    }

    private async Task StopAsync()
    {
        _receiver.Dispose();
        await _recorder.Completion;
        ChangeState(TelemetryListenerState.Stopped, error: null);
    }

    private void RaiseReadFailed(ReadFailedEventArgs failure) => ReadFailed?.Invoke(this, failure);

    private void Report(TelemetryListenerState state, int port, Exception? error)
    {
        _port = port;
        ChangeState(state, error);
    }

    private void ChangeState(TelemetryListenerState state, Exception? error)
    {
        if (Interlocked.Exchange(ref _state, (int)state) != (int)state)
        {
            StateChanged?.Invoke(this, new TelemetryListenerStateChangedEventArgs(state, error));
        }
    }
}
