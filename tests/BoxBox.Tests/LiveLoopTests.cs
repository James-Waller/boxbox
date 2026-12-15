using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using BoxBox.Telemetry;
using BoxBox.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BoxBox.Tests;

public sealed class LiveLoopTests
{
    private const ushort SupportedPacketFormat = 2026;

    private const ushort UnsupportedPacketFormat = 2025;

    private const int SupportedFormatHeaderSizeBytes = 29;

    private static readonly TimeSpan s_patience = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task PacketSentToTelemetryPortReachesParserAsync()
    {
        using IsolatedAppFactory factory = new();
        TelemetryListener listener = factory.Services.GetRequiredService<TelemetryListener>();
        await WaitUntilAsync(() => listener.State == TelemetryListenerState.Listening);
        byte[] packet = new byte[SupportedFormatHeaderSizeBytes];
        BinaryPrimitives.WriteUInt16LittleEndian(packet, SupportedPacketFormat);

        using Socket sender = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        sender.SendTo(packet, new IPEndPoint(IPAddress.Loopback, listener.Port));

        await WaitUntilAsync(() => listener.Counts.Parsed == 1);
    }

    [Fact]
    public async Task BusyTelemetryPortLeavesAppRunningWithDegradedHealthAsync()
    {
        using Socket holder = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        holder.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        int busyPort = ((IPEndPoint)holder.LocalEndPoint!).Port;
        using TelemetryPortFactory factory = new(busyPort);
        TelemetryListener listener = factory.Services.GetRequiredService<TelemetryListener>();
        await WaitUntilAsync(() => listener.State == TelemetryListenerState.PortBusy);
        using HttpClient client = factory.CreateClient();

        JsonElement health = await HealthEndpoint.GetAsync(client);

        JsonElement telemetry = HealthEndpoint.GetTelemetryCheck(health);
        Assert.Equal("Degraded", health.GetProperty("status").GetString());
        Assert.Equal("Degraded", telemetry.GetProperty("status").GetString());
        Assert.Contains(busyPort.ToString(CultureInfo.InvariantCulture), telemetry.GetProperty("description").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task HealthReportsTelemetryCountsAsync()
    {
        using IsolatedAppFactory factory = new();
        TelemetryListener listener = factory.Services.GetRequiredService<TelemetryListener>();
        await WaitUntilAsync(() => listener.State == TelemetryListenerState.Listening);
        byte[] supported = new byte[SupportedFormatHeaderSizeBytes];
        BinaryPrimitives.WriteUInt16LittleEndian(supported, SupportedPacketFormat);
        byte[] unsupported = new byte[SupportedFormatHeaderSizeBytes];
        BinaryPrimitives.WriteUInt16LittleEndian(unsupported, UnsupportedPacketFormat);
        byte[] tooShort = [0x01];

        using Socket sender = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        IPEndPoint telemetryPort = new(IPAddress.Loopback, listener.Port);
        sender.SendTo(supported, telemetryPort);
        sender.SendTo(supported, telemetryPort);
        sender.SendTo(unsupported, telemetryPort);
        sender.SendTo(tooShort, telemetryPort);
        await WaitUntilAsync(() => listener.Counts.Received == 4 && listener.Counts.TooShort == 1);
        using HttpClient client = factory.CreateClient();

        JsonElement health = await HealthEndpoint.GetAsync(client);

        JsonElement data = HealthEndpoint.GetTelemetryCheck(health).GetProperty("data");
        Assert.Equal("Healthy", health.GetProperty("status").GetString());
        Assert.Equal(4, data.GetProperty("received").GetInt64());
        Assert.Equal(0, data.GetProperty("dropped").GetInt64());
        Assert.Equal(2, data.GetProperty("parsed").GetInt64());
        Assert.Equal(1, data.GetProperty("unsupportedFormat").GetInt64());
        Assert.Equal(1, data.GetProperty("tooShort").GetInt64());
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTime giveUpAt = DateTime.UtcNow + s_patience;

        while (!condition())
        {
            Assert.True(DateTime.UtcNow < giveUpAt, $"Condition not met within {s_patience}");
            await Task.Delay(TimeSpan.FromMilliseconds(5), TestContext.Current.CancellationToken);
        }
    }

    private sealed class TelemetryPortFactory(int port) : IsolatedAppFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Telemetry:Port", port.ToString(CultureInfo.InvariantCulture));
        }
    }
}
