using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using BoxBox.Domain.Changes;
using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using BoxBox.Live;
using BoxBox.Telemetry;
using BoxBox.Telemetry.Testing;
using BoxBox.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace BoxBox.Tests;

public sealed class LiveLoopTests
{
    private const ulong LiveSessionUid = 0x0123_4567_89AB_CDEF;

    private static readonly TimeSpan s_patience = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task PacketSentToTelemetryPortReachesParserAsync()
    {
        using IsolatedAppFactory factory = new();
        TelemetryListener listener = factory.Services.GetRequiredService<TelemetryListener>();
        await WaitUntilAsync(() => listener.State == TelemetryListenerState.Listening);
        byte[] packet = SpecPacketBuilder.BuildLapData(new(), [new()]);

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
        byte[] supported = SpecPacketBuilder.BuildLapData(new(), [new()]);
        byte[] notReadYet = SpecPacketBuilder.BuildHeader(new() { PacketId = 0 });
        byte[] unsupported = SpecPacketBuilder.BuildHeader(new() { PacketFormat = 2025 });
        byte[] tooShort = [0x01];

        using Socket sender = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        IPEndPoint telemetryPort = new(IPAddress.Loopback, listener.Port);
        sender.SendTo(supported, telemetryPort);
        sender.SendTo(supported, telemetryPort);
        sender.SendTo(notReadYet, telemetryPort);
        sender.SendTo(unsupported, telemetryPort);
        sender.SendTo(tooShort, telemetryPort);
        await WaitUntilAsync(() => listener.Counts.Received == 5 && listener.Counts.TooShort == 1);
        using HttpClient client = factory.CreateClient();

        JsonElement health = await HealthEndpoint.GetAsync(client);

        JsonElement data = HealthEndpoint.GetTelemetryCheck(health).GetProperty("data");
        Assert.Equal("Healthy", health.GetProperty("status").GetString());
        Assert.Equal(5, data.GetProperty("received").GetInt64());
        Assert.Equal(0, data.GetProperty("dropped").GetInt64());
        Assert.Equal(2, data.GetProperty("parsed").GetInt64());
        Assert.Equal(1, data.GetProperty("unsupportedFormat").GetInt64());
        Assert.Equal(1, data.GetProperty("tooShort").GetInt64());
        Assert.Equal(0, data.GetProperty("wrongSize").GetInt64());
        Assert.Equal(0, data.GetProperty("unknownValue").GetInt64());
        Assert.Equal(0, data.GetProperty("parserError").GetInt64());
        Assert.Equal(0, data.GetProperty("recordingDropped").GetInt64());
        Assert.Equal(0, data.GetProperty("recordingFailed").GetInt64());
        Assert.Equal(0, data.GetProperty("applyFailed").GetInt64());
    }

    [Fact]
    public async Task LapDataAndParticipantsFromTheSpecReachTheSessionStoreAsync()
    {
        using IsolatedAppFactory factory = new();
        TelemetryListener listener = await StartListeningAsync(factory);
        SessionStore store = factory.Services.GetRequiredService<SessionStore>();
        HeaderFields header = new() { SessionUid = LiveSessionUid };

        Send(listener, SpecPacketBuilder.BuildLapData(header, [new() { CarPosition = 2, CurrentLapNum = 5 }, new() { CarPosition = 1, CurrentLapNum = 6 }]));
        await WaitUntilAsync(() => store.Current?.Cars.Length > 0);
        Send(listener, SpecPacketBuilder.BuildParticipants(header, numActiveCars: 2, [new() { Name = "Alex Testdriver", TeamId = 3 }, new() { Name = "Sam Placeholder", TeamId = 8 }]));
        await WaitUntilAsync(() => store.Current?.Cars is [_, { Driver: not null }, ..]);

        Session session = store.Current!;
        Assert.Equal(LiveSessionUid, session.SessionId);
        Assert.Equal(24, session.Cars.Length);
        Assert.Equal((2, 5, "Alex Testdriver", "Williams"), (session.Cars[0].Position, session.Cars[0].CurrentLap?.Number, session.Cars[0].Driver?.Name, session.Cars[0].Driver?.TeamName));
        Assert.Equal((1, 6, "Sam Placeholder", "McLaren"), (session.Cars[1].Position, session.Cars[1].CurrentLap?.Number, session.Cars[1].Driver?.Name, session.Cars[1].Driver?.TeamName));
        Assert.All(session.Cars.Skip(2), car => Assert.Equal(new Car(car.CarIndex), car));
    }

    [Fact]
    public async Task ReadFailuresAreCountedInHealthAndTheLiveLoopCarriesOnAsync()
    {
        using IsolatedAppFactory factory = new();
        TelemetryListener listener = await StartListeningAsync(factory);
        SessionStore store = factory.Services.GetRequiredService<SessionStore>();
        HeaderFields header = new() { SessionUid = LiveSessionUid };
        byte[] wrongSize = SpecPacketBuilder.BuildLapData(header, [new()]);
        Array.Resize(ref wrongSize, wrongSize.Length - 1);

        Send(listener, wrongSize);
        Send(listener, SpecPacketBuilder.BuildLapData(header, [new() { PitStatus = 9, CarPosition = 7 }]));
        await WaitUntilAsync(() => store.Current?.Cars is [{ Position: 7 }, ..]);
        using HttpClient client = factory.CreateClient();

        JsonElement health = await HealthEndpoint.GetAsync(client);

        JsonElement data = HealthEndpoint.GetTelemetryCheck(health).GetProperty("data");
        Assert.Equal(1, data.GetProperty("wrongSize").GetInt64());
        Assert.Equal(1, data.GetProperty("unknownValue").GetInt64());
        Assert.Equal(1, data.GetProperty("parsed").GetInt64());
        Assert.Null(store.Current!.Cars[0].PitStatus);
    }

    [Fact]
    public async Task ApplyFailureIsCountedAndTheLiveLoopCarriesOnAsync()
    {
        using RecordingLoggerProvider logs = new();
        SessionStore store = new();
        LiveLoopService liveLoop = new(
            new TelemetryListener(new TelemetryListenerOptions(), () => throw new InvalidOperationException("The listener never starts")),
            store,
            new FailureLog(logs.CreateLogger<FailureLog>()),
            logs.CreateLogger<LiveLoopService>());
        Driver driver = new("Alex Testdriver", null, null, null, IsAiControlled: false, IsTelemetryVisible: true);

        await liveLoop.ApplyChangesAsync(YieldEachAsync(new SessionStart(LiveSessionUid), new FailingUpdate(LiveSessionUid), new DriversUpdate(LiveSessionUid, [driver])));

        Assert.Equal(1, liveLoop.ApplyFailedCount);
        Assert.Same(driver, store.Current?.Cars[0].Driver);
        LogEntry entry = Assert.Single(logs.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains(nameof(FailingUpdate), entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TelemetryListenerStartsBeforeTheLiveLoopAndStopsAfterIt()
    {
        using IsolatedAppFactory factory = new();

        IHostedService[] hostedServices = [.. factory.Services.GetServices<IHostedService>()];

        Assert.True(
            Array.FindIndex(hostedServices, service => service is TelemetryListenerService) < Array.FindIndex(hostedServices, service => service is LiveLoopService),
            "Hosted services start in the order they're registered and stop in reverse, so the listener must be registered first");
    }

    [Fact]
    public async Task PlayerNamesNeverReachTheLogAsync()
    {
        const string Name = "Alex Testdriver";
        using LoggingAppFactory factory = new();
        TelemetryListener listener = await StartListeningAsync(factory);
        SessionStore store = factory.Services.GetRequiredService<SessionStore>();
        HeaderFields header = new() { SessionUid = LiveSessionUid };
        byte[] wrongSize = SpecPacketBuilder.BuildParticipants(header, numActiveCars: 1, [new() { Name = Name }]);
        Array.Resize(ref wrongSize, wrongSize.Length - 1);

        Send(listener, wrongSize);
        Send(listener, SpecPacketBuilder.BuildParticipants(header, numActiveCars: 30, [new() { Name = Name }]));
        Send(listener, SpecPacketBuilder.BuildLapData(header, [new() { ResultStatus = 9 }]));
        await WaitUntilAsync(() => store.Current?.Cars is [{ Driver: not null, CurrentLap: not null }, ..]);

        Assert.Contains(factory.Logs.Entries, entry => entry.Category == typeof(FailureLog).FullName);
        Assert.DoesNotContain(factory.Logs.Entries, entry => $"{entry.Message} {entry.Exception}".Contains(Name, StringComparison.Ordinal));
    }

    private static async Task<TelemetryListener> StartListeningAsync(IsolatedAppFactory factory)
    {
        TelemetryListener listener = factory.Services.GetRequiredService<TelemetryListener>();
        await WaitUntilAsync(() => listener.State == TelemetryListenerState.Listening);
        return listener;
    }

    private static void Send(TelemetryListener listener, byte[] packet)
    {
        using Socket sender = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        sender.SendTo(packet, new IPEndPoint(IPAddress.Loopback, listener.Port));
    }

    private static async IAsyncEnumerable<SessionChange> YieldEachAsync(params SessionChange[] changes)
    {
        foreach (SessionChange change in changes)
        {
            await Task.Yield();
            yield return change;
        }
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

    private sealed record FailingUpdate(ulong SessionId) : SessionUpdate(SessionId)
    {
        protected override Session ApplyTo(Session session) => throw new InvalidOperationException("The update failed");
    }

    private sealed class LoggingAppFactory : IsolatedAppFactory
    {
        public RecordingLoggerProvider Logs { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureLogging(logging => logging.AddProvider(Logs).SetMinimumLevel(LogLevel.Trace));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing)
            {
                Logs.Dispose();
            }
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
