using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using BoxBox.Telemetry;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BoxBox.Tests;

public sealed class LiveLoopTests
{
    private const ushort SupportedPacketFormat = 2026;

    private const int SupportedFormatHeaderSize = 29;

    private static readonly TimeSpan s_patience = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task PacketSentToTelemetryPortReachesParserAsync()
    {
        using IsolatedAppFactory factory = new();
        TelemetryListener listener = factory.Services.GetRequiredService<TelemetryListener>();
        await WaitUntilAsync(() => listener.State == TelemetryListenerState.Listening);
        byte[] packet = new byte[SupportedFormatHeaderSize];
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

        using HttpResponseMessage response = await client.GetAsync(
            new Uri("/health", UriKind.Relative),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Degraded", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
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
