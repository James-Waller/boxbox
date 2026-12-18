using System.Net;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Counting;
using BoxBox.Telemetry.Formats;
using BoxBox.Telemetry.Receiving;
using BoxBox.Telemetry.Recording;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry;

public sealed class TelemetryListener
{
    internal const int DefaultBacklogCapacity = FastestPacketsPerSecond * BacklogSeconds;

    private const int FastestPacketsPerSecond = 1_000;

    private const int BacklogSeconds = 30;

    private static readonly TimeSpan s_defaultRetryInterval = TimeSpan.FromSeconds(5);

    private readonly IPEndPoint _endpoint;

    private readonly PacketCounters _counters = new();

    private readonly IFormatParser[] _parsers;

    private readonly PacketRouter _router;

    private readonly SessionTracker _sessions;

    private readonly Channel<ReceivedPacket> _backlog;

    private readonly Channel<ReceivedPacket>? _recordingBacklog;

    private readonly OpenRecording? _openRecording;

    private readonly TimeSpan _retryInterval;

    private readonly ReceiveDatagram _receive;

    private volatile int _state = (int)TelemetryListenerState.Starting;

    private volatile int _port;

    public TelemetryListener(TelemetryListenerOptions options, OpenRecording openRecording)
        : this(
            options,
            PacketFormats.CreateSupportedParsers(),
            DefaultBacklogCapacity,
            s_defaultRetryInterval,
            static (socket, buffer) => buffer[..socket.Receive(buffer)],
            openRecording ?? throw new ArgumentNullException(nameof(openRecording)),
            DefaultBacklogCapacity)
    {
    }

    internal TelemetryListener(
        TelemetryListenerOptions options,
        IEnumerable<IFormatParser> parsers,
        int backlogCapacity,
        TimeSpan retryInterval,
        ReceiveDatagram receive,
        OpenRecording? openRecording = null,
        int recordingBacklogCapacity = DefaultBacklogCapacity)
    {
        ArgumentNullException.ThrowIfNull(options);

        _endpoint = new IPEndPoint(options.ListenOnNetwork ? IPAddress.Any : IPAddress.Loopback, options.Port);
        _port = options.Port;
        _parsers = [.. parsers];
        _router = new PacketRouter(_parsers, _counters, RaiseReadFailed);
        _sessions = new SessionTracker(_parsers);
        _retryInterval = retryInterval;
        _receive = receive;
        _backlog = Channel.CreateBounded<ReceivedPacket>(
            new BoundedChannelOptions(backlogCapacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = true,
            },
            _ => _counters.IncrementDroppedCount());
        _openRecording = openRecording;
        _recordingBacklog = openRecording is null
            ? null
            : Channel.CreateBounded<ReceivedPacket>(
                new BoundedChannelOptions(recordingBacklogCapacity)
                {
                    FullMode = BoundedChannelFullMode.DropWrite,
                    SingleReader = true,
                    SingleWriter = true,
                },
                _ => _counters.IncrementRecordingDroppedCount());
    }

    public event EventHandler<TelemetryListenerStateChangedEventArgs>? StateChanged;

    public event EventHandler<ReadFailedEventArgs>? ReadFailed;

    public TelemetryListenerState State => (TelemetryListenerState)_state;

    public int Port => _port;

    public TelemetryCounts Counts => _counters.TakeSnapshot();

    public async IAsyncEnumerable<SessionUpdate> ReadUpdatesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (!BitConverter.IsLittleEndian)
        {
            throw new PlatformNotSupportedException("BoxBox reads the game's little-endian packets directly, so it can't run on a big-endian machine");
        }

        try
        {
            await using SessionRecorder? recorder = _recordingBacklog is null
                ? null
                : new SessionRecorder(_recordingBacklog.Reader, _openRecording!, _parsers, _counters);
            recorder?.Start();

            using UdpReceiveLoop receiveLoop = new(_endpoint, _backlog.Writer, _recordingBacklog?.Writer, _sessions, _counters, _retryInterval, _receive, Report);
            receiveLoop.Start();

            await foreach (SessionUpdate update in _router.RouteAllAsync(ReadBacklogAsync(cancellationToken)))
            {
                yield return update;
            }
        }
        finally
        {
            ChangeState(TelemetryListenerState.Stopped, error: null);
        }
    }

    private async IAsyncEnumerable<ReceivedPacket> ReadBacklogAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (await TryWaitForPacketsAsync(cancellationToken))
        {
            while (!cancellationToken.IsCancellationRequested && _backlog.Reader.TryRead(out ReceivedPacket packet))
            {
                yield return packet;
            }
        }
    }

    private async ValueTask<bool> TryWaitForPacketsAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _backlog.Reader.WaitToReadAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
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
