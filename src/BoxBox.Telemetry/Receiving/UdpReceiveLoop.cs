using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Channels;
using BoxBox.Telemetry.Counting;

namespace BoxBox.Telemetry.Receiving;

internal sealed class UdpReceiveLoop : IDisposable
{
    private const int LargestUdpDatagramBytes = 65_535;

    private const int KernelReceiveBufferBytes = 1024 * 1024;

    private const int AnyFreePort = 0;

    private readonly IPEndPoint _endpoint;

    private readonly ChannelWriter<ReceivedPacket> _packets;

    private readonly ChannelWriter<ReceivedPacket>? _recording;

    private readonly SessionTracker _sessions;

    private readonly PacketCounters _counters;

    private readonly TimeSpan _retryInterval;

    private readonly ReceiveDatagram _receive;

    private readonly ReportState _report;

    private readonly CancellationTokenSource _stopSource = new();

    private readonly Lock _socketLock = new();

    private readonly Thread _thread;

    private Socket? _socket;

    public UdpReceiveLoop(
        IPEndPoint endpoint,
        ChannelWriter<ReceivedPacket> packets,
        ChannelWriter<ReceivedPacket>? recording,
        SessionTracker sessions,
        PacketCounters counters,
        TimeSpan retryInterval,
        ReceiveDatagram receive,
        ReportState report)
    {
        _endpoint = endpoint;
        _packets = packets;
        _recording = recording;
        _sessions = sessions;
        _counters = counters;
        _retryInterval = retryInterval;
        _receive = receive;
        _report = report;
        _thread = new Thread(Run) { IsBackground = true, Name = "BoxBox telemetry receive" };
    }

    public void Start() => _thread.Start();

    public void Dispose()
    {
        _stopSource.Cancel();

        lock (_socketLock)
        {
            _socket?.Dispose();
        }

        _thread.Join();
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
            _counters.IncrementReceivedCount();
            ReceivedPacket packet = new(datagram.ToArray(), stopwatchTimestamp, _sessions.Track(datagram));
            _packets.TryWrite(packet);
            _recording?.TryWrite(packet);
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
