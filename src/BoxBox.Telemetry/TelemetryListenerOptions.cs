using System.ComponentModel.DataAnnotations;
using System.Net;

namespace BoxBox.Telemetry;

public sealed class TelemetryListenerOptions
{
    public const int GameDefaultPort = 20777;

    [Range(IPEndPoint.MinPort, IPEndPoint.MaxPort)]
    public int Port { get; set; } = GameDefaultPort;

    public bool ListenOnNetwork { get; set; }
}
