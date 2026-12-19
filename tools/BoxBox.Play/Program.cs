using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using BoxBox.Telemetry;
using BoxBox.Telemetry.Recording;
using BoxBox.Telemetry.Replaying;

const string Usage = "Usage: dotnet run --project tools/BoxBox.Play -- <recording folder> [--port <port>]";

if (!TryReadArguments(args, out string? folder, out int port))
{
    Console.Error.WriteLine(Usage);
    return 1;
}

using CancellationTokenSource stopSource = new();
Console.CancelKeyPress += (_, cancel) =>
{
    cancel.Cancel = true;
    stopSource.Cancel();
};

using Socket sender = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
IPEndPoint boxBox = new(IPAddress.Loopback, port);
long sentCount = 0;

try
{
    using TelemetryReplay replay = TelemetryReplay.Open(folder);
    Console.WriteLine($"Playing {folder} {(replay.HasNames ? "with names" : "without names")} to UDP port {port}. Press Ctrl+C to stop");

    await foreach (ReadOnlyMemory<byte> packet in replay.ReadPacketsAsync(ReplayPace.Recorded, stopSource.Token))
    {
        await sender.SendToAsync(packet, boxBox, stopSource.Token);
        sentCount++;
    }
}
catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
{
    Console.Error.WriteLine($"{folder} has no {RecordingFileNames.Telemetry}, so it isn't a BoxBox recording");
    return 1;
}
catch (InvalidDataException exception)
{
    Console.Error.WriteLine($"Couldn't play {folder}: {exception.Message}");
    return 1;
}
catch (OperationCanceledException) when (stopSource.IsCancellationRequested)
{
}

Console.WriteLine($"Sent {sentCount} packets");
return 0;

static bool TryReadArguments(string[] args, [NotNullWhen(true)] out string? folder, out int port)
{
    port = TelemetryListenerOptions.GameDefaultPort;
    folder = null;

    switch (args)
    {
        case [string onlyFolder]:
            folder = onlyFolder;
            return true;
        case [string folderBeforePort, "--port", string portText]
            when int.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out port) && port is > IPEndPoint.MinPort and <= IPEndPoint.MaxPort:
            folder = folderBeforePort;
            return true;
        default:
            return false;
    }
}
