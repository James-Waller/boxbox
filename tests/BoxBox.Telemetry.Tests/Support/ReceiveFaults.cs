using System.Net.Sockets;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class ReceiveFaults
{
    private int _failNextReceive;

    public void FailNextReceive() => Volatile.Write(ref _failNextReceive, 1);

    public int Receive(Socket socket, Span<byte> datagram)
    {
        int length = socket.Receive(datagram);

        if (Interlocked.Exchange(ref _failNextReceive, 0) == 1)
        {
            throw new SocketException((int)SocketError.ConnectionReset);
        }

        return length;
    }
}
