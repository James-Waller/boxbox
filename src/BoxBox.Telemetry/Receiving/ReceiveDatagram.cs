using System.Net.Sockets;

namespace BoxBox.Telemetry.Receiving;

internal delegate int ReceiveDatagram(Socket socket, Span<byte> datagram);
