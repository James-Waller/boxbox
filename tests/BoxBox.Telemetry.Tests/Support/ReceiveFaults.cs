using System.Net.Sockets;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class ReceiveFaults
{
    private bool _shouldFailNextReceive;

    public void FailNextReceive() => Volatile.Write(ref _shouldFailNextReceive, true);

    public ReadOnlySpan<byte> Receive(Socket socket, Span<byte> buffer)
    {
        int length = socket.Receive(buffer);

        if (Interlocked.Exchange(ref _shouldFailNextReceive, false))
        {
            throw new SocketException((int)SocketError.ConnectionReset);
        }

        return buffer[..length];
    }
}
