using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace BoxBox.Telemetry.Tests.Support;

internal static class Network
{
    public static IPAddress? FindLanAddress() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(networkInterface => networkInterface.OperationalStatus != OperationalStatus.Down
                && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(networkInterface => networkInterface.GetIPProperties().UnicastAddresses)
            .Select(unicast => unicast.Address)
            .FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address));

    public static Socket CreateSender() => new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);

    public static Socket HoldPort(IPAddress address)
    {
        Socket holder = CreateSender();
        holder.Bind(new IPEndPoint(address, 0));
        return holder;
    }

    public static int GetLocalPort(Socket socket) => ((IPEndPoint)socket.LocalEndPoint!).Port;
}
