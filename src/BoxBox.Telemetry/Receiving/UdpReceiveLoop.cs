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

    private readonly PacketCounters _counters;

    private readonly TimeSpan _retryInterval;

    private readonly ReceiveDatagram _receive;

    private readonly ReportState _report;

    private readonly CancellationTokenSource _stop = new();

    private readonly Lock _socketLock = new();

    private readonly Thread _thread;

    private Socket? _socket;

    public UdpReceiveLoop(
        IPEndPoint endpoint,
        ChannelWriter<ReceivedPacket> packets,
        PacketCounters counters,
        TimeSpan retryInterval,
        ReceiveDatagram receive,
        ReportState report)
    {
        _endpoint = endpoint;
        _packets = packets;
        _counters = counters;
        _retryInterval = retryInterval;
        _receive = receive;
        _report = report;
        _thread = new Thread(Run) { IsBackground = true, Name = "BoxBox telemetry receive" };
    }

    public void Start() => _thread.Start();

    public void Dispose()
    {
        _stop.Cancel();

        lock (_socketLock)
        {
            _socket?.Dispose();
        }

        _thread.Join();
        _stop.Dispose();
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

            if (WaitToRetryOrStop())
            {
                return;
            }
        }
    }

    private Socket? TryOpen()
    {
        while (!_stop.IsCancellationRequested)
        {
            if (IsPortAlreadyInUse())
            {
                _report(TelemetryListenerState.PortBusy, _endpoint.Port, null);
            }
            else if (TryBind() is Socket socket)
            {
                lock (_socketLock)
                {
                    if (_stop.IsCancellationRequested)
                    {
                        socket.Dispose();
                        return null;
                    }

                    _socket = socket;
                }

                _report(TelemetryListenerState.Listening, ((IPEndPoint)socket.LocalEndPoint!).Port, null);
                return socket;
            }

            if (WaitToRetryOrStop())
            {
                return null;
            }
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
                return _stop.IsCancellationRequested ? null : exception;
            }

            long stopwatchTimestamp = Stopwatch.GetTimestamp();
            _counters.IncrementReceivedCount();
            _packets.TryWrite(new ReceivedPacket(datagram.ToArray(), stopwatchTimestamp));
        }
    }

    private bool WaitToRetryOrStop() => _stop.Token.WaitHandle.WaitOne(_retryInterval);

    private void Close(Socket socket)
    {
        lock (_socketLock)
        {
            socket.Dispose();
            _socket = null;
        }
    }
}
