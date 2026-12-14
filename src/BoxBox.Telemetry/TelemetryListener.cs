using System.Net;
using System.Threading.Channels;
using BoxBox.Telemetry.Counting;
using BoxBox.Telemetry.Formats;
using BoxBox.Telemetry.Receiving;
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

    private readonly PacketRouter _router;

    private readonly Channel<ReceivedPacket> _backlog;

    private readonly TimeSpan _retryInterval;

    private readonly ReceiveDatagram _receive;

    private volatile int _state = (int)TelemetryListenerState.Starting;

    private volatile int _port;

    public TelemetryListener(TelemetryListenerOptions options)
        : this(
            options,
            PacketFormats.CreateSupportedParsers(),
            DefaultBacklogCapacity,
            s_defaultRetryInterval,
            static (socket, buffer) => buffer[..socket.Receive(buffer)])
    {
    }

    internal TelemetryListener(
        TelemetryListenerOptions options,
        IEnumerable<IPacketParser> parsers,
        int backlogCapacity,
        TimeSpan retryInterval,
        ReceiveDatagram receive)
    {
        ArgumentNullException.ThrowIfNull(options);

        _endpoint = new IPEndPoint(options.ListenOnNetwork ? IPAddress.Any : IPAddress.Loopback, options.Port);
        _port = options.Port;
        _router = new PacketRouter(parsers, _counters);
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
    }

    public event EventHandler<TelemetryListenerStateChangedEventArgs>? StateChanged;

    public TelemetryListenerState State => (TelemetryListenerState)_state;

    public int Port => _port;

    public TelemetryCounts Counts => _counters.TakeSnapshot();

    internal int BacklogCount => _backlog.Reader.Count;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (!BitConverter.IsLittleEndian)
        {
            throw new PlatformNotSupportedException("BoxBox reads the game's little-endian packets directly, so it can't run on a big-endian machine");
        }

        try
        {
            using UdpReceiveLoop receiveLoop = new(_endpoint, _backlog.Writer, _counters, _retryInterval, _receive, Report);
            receiveLoop.Start();

            await foreach (ReceivedPacket packet in _backlog.Reader.ReadAllAsync(cancellationToken))
            {
                _router.Route(packet.Data.Span);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            ChangeState(TelemetryListenerState.Stopped, error: null);
        }
    }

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
