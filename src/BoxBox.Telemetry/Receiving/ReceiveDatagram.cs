using System.Net.Sockets;

namespace BoxBox.Telemetry.Receiving;

internal delegate ReadOnlySpan<byte> ReceiveDatagram(Socket socket, Span<byte> buffer);
