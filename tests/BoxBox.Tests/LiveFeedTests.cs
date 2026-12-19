using System.Net;
using System.Net.Sockets;
using BoxBox.Domain.Changes;
using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using BoxBox.Feed;
using BoxBox.Live;
using BoxBox.Telemetry;
using BoxBox.Telemetry.Testing;
using BoxBox.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace BoxBox.Tests;

public sealed class LiveFeedTests : IAsyncLifetime
{
    private const ulong SessionId = 1;

    private static readonly TimeSpan s_patience = TimeSpan.FromSeconds(10);

    private static readonly Driver s_driver = new("Alex Testdriver", "Williams", [new RgbColour(0, 90, 255)], 23, IsAiControlled: false, IsTelemetryVisible: true);

    private readonly FakeTimeProvider _time = new();

    private readonly SessionStore _store = new();

    private readonly LiveFeed _feed;

    private readonly IAsyncEnumerator<LiveMessage> _messages;

    public LiveFeedTests()
    {
        _feed = new LiveFeed(_store, new TelemetryListener(new TelemetryListenerOptions(), () => throw new InvalidOperationException("The listener never starts")), _time);
        _messages = _feed.ReadMessagesAsync(TestContext.Current.CancellationToken).GetAsyncEnumerator(TestContext.Current.CancellationToken);
    }

    public async ValueTask InitializeAsync() => await _feed.StartAsync(TestContext.Current.CancellationToken);

    public async ValueTask DisposeAsync()
    {
        await _feed.StopAsync(CancellationToken.None);
        _feed.Dispose();
    }

    [Fact]
    public void ThereAreThirtySnapshotsASecond() => Assert.Equal(30, Math.Round(TimeSpan.FromSeconds(1) / LiveFeed.TickInterval));

    [Fact]
    public async Task FirstMessageCarriesTheWholeStateWithoutWaitingForATickAsync()
    {
        _store.Apply(new SessionStart(SessionId));
        _store.Apply(RunningOrder(playerCarIndex: 1, Entry(position: 2), Entry(position: 1)));
        _store.Apply(new DriversUpdate(SessionId, [s_driver, null]));
        await TickAsync();
        IAsyncEnumerator<LiveMessage> messages = _feed.ReadMessagesAsync(TestContext.Current.CancellationToken).GetAsyncEnumerator(TestContext.Current.CancellationToken);

        ValueTask<bool> moved = messages.MoveNextAsync();

        Assert.True(moved.IsCompleted, "A new connection's first message mustn't wait for a tick");
        await moved;
        LiveMessage message = messages.Current;
        Assert.Equal([(0, 2), (1, 1)], message.Snapshot.Cars.Select(car => (car.CarIndex, car.Position)));
        Assert.Equal(1, message.Drivers?.PlayerCarIndex);
        DriverEntry driver = Assert.Single(message.Drivers!.Cars);
        Assert.Equal((0, "Alex Testdriver", 23), (driver.CarIndex, driver.Name, driver.RaceNumber));
        Assert.Equal([new RgbColour(0, 90, 255)], driver.LiveryColours);
        Assert.Equal(new GameStatus(TelemetryListenerState.Starting, TelemetryListenerOptions.GameDefaultPort, IsReceiving: false), message.Status);
    }

    [Fact]
    public async Task EachTickSendsTheLatestSnapshotAsync()
    {
        _store.Apply(new SessionStart(SessionId));
        await TickAsync();
        await ReadAsync();
        _store.Apply(RunningOrder(playerCarIndex: null, Entry(position: 3)));

        ValueTask<bool> moved = _messages.MoveNextAsync();
        Assert.False(moved.IsCompleted, "The snapshot mustn't be sent before the tick");
        await TickAsync();
        await moved.AsTask().WaitAsync(s_patience, TestContext.Current.CancellationToken);

        Assert.Equal(3, Assert.Single(_messages.Current.Snapshot.Cars).Position);
    }

    [Fact]
    public async Task SlowReaderGetsOnlyTheLatestSnapshotRatherThanAQueueAsync()
    {
        _store.Apply(new SessionStart(SessionId));
        await TickAsync();
        await ReadAsync();

        foreach (int position in (int[])[3, 4, 5])
        {
            _store.Apply(RunningOrder(playerCarIndex: null, Entry(position)));
            await TickAsync();
        }

        ValueTask<bool> moved = _messages.MoveNextAsync();
        Assert.False(moved.IsCompleted, "A reader that falls behind waits for the next tick rather than reading old ones");
        await TickAsync();
        await moved.AsTask().WaitAsync(s_patience, TestContext.Current.CancellationToken);
        Assert.Equal(5, Assert.Single(_messages.Current.Snapshot.Cars).Position);
        Assert.False(_messages.MoveNextAsync().AsTask().IsCompleted, "Nothing should be queued behind the latest snapshot");
    }

    [Fact]
    public async Task TickWithNothingNewSendsNothingAsync()
    {
        _store.Apply(new SessionStart(SessionId));
        _store.Apply(RunningOrder(playerCarIndex: null, Entry(position: 1)));
        await TickAsync();
        await ReadAsync();

        await TickAsync();
        await TickAsync();

        Assert.False(_messages.MoveNextAsync().AsTask().IsCompleted);
    }

    [Fact]
    public async Task DriversAreSentOnlyWhenTheyChangeAsync()
    {
        _store.Apply(new SessionStart(SessionId));
        _store.Apply(new DriversUpdate(SessionId, [s_driver]));
        await TickAsync();
        await ReadAsync();

        _store.Apply(new DriversUpdate(SessionId, [s_driver with { LiveryColours = [new RgbColour(0, 90, 255)] }]));
        _store.Apply(RunningOrder(playerCarIndex: null, Entry(position: 1)));
        LiveMessage unchanged = await ReadAfterTickAsync();
        _store.Apply(new DriversUpdate(SessionId, [s_driver with { RaceNumber = 4 }]));
        LiveMessage changed = await ReadAfterTickAsync();

        Assert.Null(unchanged.Drivers);
        Assert.Equal(4, Assert.Single(changed.Drivers!.Cars).RaceNumber);
    }

    [Fact]
    public async Task PlayersCarChangeIsSentWithTheDriversAsync()
    {
        _store.Apply(new SessionStart(SessionId));
        _store.Apply(RunningOrder(playerCarIndex: 0, Entry(position: 1), Entry(position: 2)));
        await TickAsync();
        await ReadAsync();

        _store.Apply(RunningOrder(playerCarIndex: 1, Entry(position: 1), Entry(position: 2)));
        LiveMessage message = await ReadAfterTickAsync();

        Assert.Equal(1, message.Drivers?.PlayerCarIndex);
    }

    [Fact]
    public async Task NewSessionClearsTheRunningOrderAndDriversAsync()
    {
        _store.Apply(new SessionStart(SessionId));
        _store.Apply(RunningOrder(playerCarIndex: 0, Entry(position: 1)));
        _store.Apply(new DriversUpdate(SessionId, [s_driver]));
        await TickAsync();
        await ReadAsync();

        _store.Apply(new SessionStart(SessionId + 1));
        LiveMessage message = await ReadAfterTickAsync();

        Assert.Empty(message.Snapshot.Cars);
        Assert.NotNull(message.Drivers);
        Assert.Null(message.Drivers.PlayerCarIndex);
        Assert.Empty(message.Drivers.Cars);
    }

    [Fact]
    public async Task StatusShowsReceivingWhilePacketsArriveAndWaitingOnceTheyStopAsync()
    {
        FakeTimeProvider time = new();
        using FakeTimeAppFactory factory = new(time);
        TelemetryListener listener = factory.Services.GetRequiredService<TelemetryListener>();
        LiveFeed feed = factory.Services.GetRequiredService<LiveFeed>();
        await WaitUntilAsync(() => listener.State == TelemetryListenerState.Listening);
        Assert.False(feed.Latest.Status.IsReceiving);

        using (Socket sender = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
        {
            sender.SendTo(SpecPacketBuilder.BuildLapData(new(), [new()]), new IPEndPoint(IPAddress.Loopback, listener.Port));
        }

        await WaitUntilAsync(() => listener.Counts.Received == 1);
        time.Advance(LiveFeed.TickInterval);
        await WaitUntilAsync(() => feed.Latest.Status.IsReceiving);
        time.Advance(LiveFeed.ReceivingTimeout);
        await WaitUntilAsync(() => !feed.Latest.Status.IsReceiving);
        Assert.Equal(new GameStatus(TelemetryListenerState.Listening, listener.Port, IsReceiving: false), feed.Latest.Status);
    }

    private static RunningOrderUpdate RunningOrder(int? playerCarIndex, params RunningOrderEntry?[] entries) => new(SessionId, [.. entries], playerCarIndex);

    private static RunningOrderEntry Entry(int position) =>
        new(
            position,
            PitStatus.None,
            ResultStatus.Running,
            new CurrentLap(Number: 1, DistanceM: 0, TimeMs: 0, IsValid: true),
            new Timing(GapToCarAheadMs: null, GapToLeaderMs: null, LastLapTimeMs: null),
            new Penalties(0, 0, 0, 0, 0));

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTime giveUpAt = DateTime.UtcNow + s_patience;

        while (!condition())
        {
            Assert.True(DateTime.UtcNow < giveUpAt, $"Condition not met within {s_patience}");
            await Task.Delay(TimeSpan.FromMilliseconds(5), TestContext.Current.CancellationToken);
        }
    }

    private async Task TickAsync()
    {
        LiveState before = _feed.Latest;
        _time.Advance(LiveFeed.TickInterval);
        await WaitUntilAsync(() => !ReferenceEquals(before, _feed.Latest));
    }

    private async Task<LiveMessage> ReadAsync()
    {
        Assert.True(await _messages.MoveNextAsync().AsTask().WaitAsync(s_patience, TestContext.Current.CancellationToken));
        return _messages.Current;
    }

    private async Task<LiveMessage> ReadAfterTickAsync()
    {
        ValueTask<bool> moved = _messages.MoveNextAsync();
        await TickAsync();
        Assert.True(await moved.AsTask().WaitAsync(s_patience, TestContext.Current.CancellationToken));
        return _messages.Current;
    }

    private sealed class FakeTimeAppFactory(TimeProvider time) : IsolatedAppFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.AddSingleton(time));
        }
    }
}
