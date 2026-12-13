using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;
using BoxBox.Telemetry.Receiving;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry;

public sealed class TelemetryListener
{
    internal const int DefaultBacklogCapacity = FastestPacketsPerSecond * BacklogSeconds;

    private const int FastestPacketsPerSecond = 1_000;

    private const int BacklogSeconds = 30;

    private static readonly TimeSpan s_defaultPortRetryInterval = TimeSpan.FromSeconds(5);

    private readonly IPEndPoint _endpoint;

    private readonly PacketCounters _counters = new();

    private readonly PacketRouter _router;

    private readonly Channel<ReceivedPacket> _backlog;

    private readonly TimeSpan _portRetryInterval;

    private volatile int _state = (int)TelemetryListenerState.Starting;

    private volatile int _port;

    public TelemetryListener(TelemetryListenerOptions options)
        : this(options, PacketRouter.SupportedFormats(), DefaultBacklogCapacity, s_defaultPortRetryInterval)
    {
    }

    internal TelemetryListener(
        TelemetryListenerOptions options,
        IEnumerable<IPacketParser> parsers,
        int backlogCapacity,
        TimeSpan portRetryInterval)
    {
        ArgumentNullException.ThrowIfNull(options);

        _endpoint = new IPEndPoint(options.ListenOnNetwork ? IPAddress.Any : IPAddress.Loopback, options.Port);
        _port = options.Port;
        _router = new PacketRouter(parsers, _counters);
        _portRetryInterval = portRetryInterval;
        _backlog = Channel.CreateBounded<ReceivedPacket>(
            new BoundedChannelOptions(backlogCapacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = true,
            },
            _ => _counters.CountDropped());
    }

    public event EventHandler<TelemetryListenerState>? StateChanged;

    public TelemetryListenerState State => (TelemetryListenerState)_state;

    public int Port => _port;

    public TelemetryCounts Counts => _counters.Snapshot();

    internal int Backlog => _backlog.Reader.Count;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (!BitConverter.IsLittleEndian)
        {
            throw new PlatformNotSupportedException("BoxBox reads the game's little-endian packets directly, so it can't run on a big-endian machine");
        }

        try
        {
            using UdpReceiveLoop receiveLoop = await BindAsync(cancellationToken);
            _port = receiveLoop.Port;
            ChangeState(TelemetryListenerState.Listening);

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
            ChangeState(TelemetryListenerState.Stopped);
        }
    }

    private async Task<UdpReceiveLoop> BindAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            try
            {
                return UdpReceiveLoop.Start(_endpoint, _backlog.Writer, _counters);
            }
            catch (SocketException exception) when (exception.SocketErrorCode is SocketError.AddressAlreadyInUse or SocketError.AccessDenied)
            {
                ChangeState(TelemetryListenerState.PortBusy);
            }

            await Task.Delay(_portRetryInterval, cancellationToken);
        }
    }

    private void ChangeState(TelemetryListenerState state)
    {
        if (Interlocked.Exchange(ref _state, (int)state) != (int)state)
        {
            StateChanged?.Invoke(this, state);
        }
    }
}
