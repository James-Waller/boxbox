using System.Net.Sockets;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class ReceiveFaults
{
    private int _failNextReceive;

    public void FailNextReceive() => Volatile.Write(ref _failNextReceive, 1);

    public ReadOnlySpan<byte> Receive(Socket socket, Span<byte> buffer)
    {
        int length = socket.Receive(buffer);

        if (Interlocked.Exchange(ref _failNextReceive, 0) == 1)
        {
            throw new SocketException((int)SocketError.ConnectionReset);
        }

        return buffer[..length];
    }
}
