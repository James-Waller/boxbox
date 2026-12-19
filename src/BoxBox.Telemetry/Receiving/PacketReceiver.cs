using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Channels;
using BoxBox.Telemetry.Listening;
using BoxBox.Telemetry.Routing;

namespace BoxBox.Telemetry.Receiving;

internal sealed class PacketReceiver : IDisposable
{
    private const int LargestUdpDatagramBytes = 65_535;

    private const int KernelReceiveBufferBytes = 1024 * 1024;

    private const int AnyFreePort = 0;

    private readonly IPEndPoint _endpoint;

    private readonly Channel<ReceivedPacket> _packets;

    private readonly ChannelWriter<ReceivedPacket> _recording;

    private readonly SessionTracker _sessionTracker;

    private readonly TimeSpan _retryInterval;

    private readonly ReceiveDatagram _receive;

    private readonly ReportState _report;

    private readonly CancellationTokenSource _stopSource = new();

    private readonly Lock _socketLock = new();

    private readonly Thread _thread;

    private Socket? _socket;

    private long _receivedCount;

    private long _droppedCount;

    public PacketReceiver(
        IPEndPoint endpoint,
        ParserLookup parsers,
        ChannelWriter<ReceivedPacket> recording,
        TelemetryListenerSettings settings,
        ReportState report)
    {
        _endpoint = endpoint;
        _packets = Channel.CreateBounded<ReceivedPacket>(
            new BoundedChannelOptions(settings.BacklogCapacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = true,
            },
            _ => Interlocked.Increment(ref _droppedCount));
        _recording = recording;
        _sessionTracker = new SessionTracker(parsers);
        _retryInterval = settings.RetryInterval;
        _receive = settings.Receive;
        _report = report;
        _thread = new Thread(Run) { IsBackground = true, Name = "BoxBox telemetry receive" };
    }

    public ChannelReader<ReceivedPacket> Packets => _packets.Reader;

    public long ReceivedCount => Interlocked.Read(ref _receivedCount);

    public long DroppedCount => Interlocked.Read(ref _droppedCount);

    public void Start() => _thread.Start();

    public void Dispose()
    {
        _stopSource.Cancel();

        lock (_socketLock)
        {
            _socket?.Dispose();
        }

        if (_thread.IsAlive)
        {
            _thread.Join();
        }

        _packets.Writer.TryComplete();
        _stopSource.Dispose();
    }

    private void Run()
    {
        byte[] buffer = new byte[LargestUdpDatagramBytes];

        while (TryOpen() is Socket socket)
        {
            int port = ((IPEndPoint)socket.LocalEndPoint!).Port;
            Exception? error = ReceiveUntilError(socket, buffer);
            Close(socket);

            if (error is null)
            {
                return;
            }

            _report(TelemetryListenerState.Reopening, port, error);
            WaitBeforeRetrying();
        }
    }

    private Socket? TryOpen()
    {
        while (!_stopSource.IsCancellationRequested)
        {
            if (IsPortAlreadyInUse())
            {
                _report(TelemetryListenerState.PortBusy, _endpoint.Port, null);
            }
            else if (TryBind() is Socket socket)
            {
                lock (_socketLock)
                {
                    if (_stopSource.IsCancellationRequested)
                    {
                        socket.Dispose();
                        return null;
                    }

                    _socket = socket;
                }

                _report(TelemetryListenerState.Listening, ((IPEndPoint)socket.LocalEndPoint!).Port, null);
                return socket;
            }

            WaitBeforeRetrying();
        }

        return null;
    }

    private bool IsPortAlreadyInUse()
    {
        if (_endpoint.Port == AnyFreePort)
        {
            return false;
        }

        try
        {
            return IPGlobalProperties.GetIPGlobalProperties()
                .GetActiveUdpListeners()
                .Any(listener => listener.Port == _endpoint.Port);
        }
        catch (NetworkInformationException)
        {
            return false;
        }
    }

    private Socket? TryBind()
    {
        Socket socket = CreateUnsharedSocket();

        try
        {
            socket.Bind(_endpoint);
            return socket;
        }
        catch (SocketException exception)
        {
            socket.Dispose();
            ReportOpenFailure(exception);
            return null;
        }
    }

    private static Socket CreateUnsharedSocket()
    {
        Socket socket = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)
        {
            ReceiveBufferSize = KernelReceiveBufferBytes,
        };

        if (OperatingSystem.IsWindows())
        {
            socket.ExclusiveAddressUse = true;
        }

        return socket;
    }

    private void ReportOpenFailure(SocketException exception)
    {
        if (exception.SocketErrorCode is SocketError.AddressAlreadyInUse or SocketError.AccessDenied)
        {
            _report(TelemetryListenerState.PortBusy, _endpoint.Port, null);
        }
        else
        {
            _report(TelemetryListenerState.Reopening, _endpoint.Port, exception);
        }
    }

    private Exception? ReceiveUntilError(Socket socket, byte[] buffer)
    {
        while (true)
        {
            ReadOnlySpan<byte> datagram;

            try
            {
                datagram = _receive(socket, buffer);
            }
            catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
            {
                return _stopSource.IsCancellationRequested ? null : exception;
            }

            long stopwatchTimestamp = Stopwatch.GetTimestamp();
            Interlocked.Increment(ref _receivedCount);
            ReceivedPacket packet = new(datagram.ToArray(), stopwatchTimestamp, _sessionTracker.Stamp(datagram));
            _packets.Writer.TryWrite(packet);
            _recording.TryWrite(packet);
        }
    }

    private void WaitBeforeRetrying() => _stopSource.Token.WaitHandle.WaitOne(_retryInterval);

    private void Close(Socket socket)
    {
        lock (_socketLock)
        {
            socket.Dispose();
            _socket = null;
        }
    }
}
