using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;

namespace BoxBox.Telemetry.Receiving;

internal sealed class UdpReceiveLoop : IDisposable
{
    private const int LargestUdpDatagramBytes = 65_535;

    private const int KernelReceiveBufferBytes = 1024 * 1024;

    private readonly Socket _socket;

    private readonly ChannelWriter<ReceivedPacket> _packets;

    private readonly PacketCounters _counters;

    private readonly Thread _thread;

    private volatile bool _stopping;

    private UdpReceiveLoop(Socket socket, ChannelWriter<ReceivedPacket> packets, PacketCounters counters)
    {
        _socket = socket;
        _packets = packets;
        _counters = counters;
        _thread = new Thread(Receive) { IsBackground = true, Name = "BoxBox telemetry receive" };
    }

    public int Port => ((IPEndPoint)_socket.LocalEndPoint!).Port;

    public static UdpReceiveLoop Start(IPEndPoint endpoint, ChannelWriter<ReceivedPacket> packets, PacketCounters counters)
    {
        Socket socket = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)
        {
            ReceiveBufferSize = KernelReceiveBufferBytes,
        };

        try
        {
            socket.Bind(endpoint);
        }
        catch (SocketException)
        {
            socket.Dispose();
            throw;
        }

        UdpReceiveLoop receiveLoop = new(socket, packets, counters);
        receiveLoop._thread.Start();
        return receiveLoop;
    }

    public void Dispose()
    {
        _stopping = true;
        _socket.Dispose();
        _thread.Join();
    }

    private void Receive()
    {
        byte[] datagram = new byte[LargestUdpDatagramBytes];

        while (true)
        {
            int length;

            try
            {
                length = _socket.Receive(datagram);
            }
            catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
            {
                _packets.TryComplete(_stopping ? null : exception);
                return;
            }

            _counters.CountReceived();
            _packets.TryWrite(new ReceivedPacket(datagram.AsSpan(0, length).ToArray(), Stopwatch.GetTimestamp()));
        }
    }
}
