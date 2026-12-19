using System.Text.Json;
using BoxBox.Domain.Changes;
using BoxBox.Domain.Models;
using BoxBox.Domain.Updates;
using BoxBox.Feed;
using BoxBox.Live;
using BoxBox.Tests.Support;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BoxBox.Tests;

public sealed class LiveHubTests
{
    private const ulong SessionId = 1;

    private static readonly TimeSpan s_patience = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task BrowserConnectingMidSessionGetsTheCurrentStateStraightAwayAsync()
    {
        using IsolatedAppFactory factory = new();
        SessionStore store = factory.Services.GetRequiredService<SessionStore>();
        LiveFeed feed = factory.Services.GetRequiredService<LiveFeed>();
        store.Apply(new SessionStart(SessionId));
        store.Apply(new RunningOrderUpdate(SessionId, [Entry(position: 2, PitStatus.InPitLane), Entry(position: 1, PitStatus.None)], PlayerCarIndex: 0));
        store.Apply(new DriversUpdate(SessionId, [new Driver("Alex Testdriver", "Williams", [new RgbColour(0, 90, 255)], 23, IsAiControlled: false, IsTelemetryVisible: true), null]));
        await WaitUntilAsync(() => feed.Latest.Drivers.Cars.Count == 1);
        await using HubConnection connection = Connect(factory, origin: null);
        await connection.StartAsync(TestContext.Current.CancellationToken);

        JsonElement message = await ReadFirstMessageAsync(connection);

        JsonElement leader = message.GetProperty("snapshot").GetProperty("cars")[1];
        Assert.Equal(1, leader.GetProperty("position").GetInt32());
        Assert.Equal("running", leader.GetProperty("resultStatus").GetString());
        Assert.Equal("inPitLane", message.GetProperty("snapshot").GetProperty("cars")[0].GetProperty("pitStatus").GetString());
        JsonElement drivers = message.GetProperty("drivers");
        Assert.Equal(0, drivers.GetProperty("playerCarIndex").GetInt32());
        Assert.Equal("Alex Testdriver", drivers.GetProperty("cars")[0].GetProperty("name").GetString());
        Assert.Equal(90, drivers.GetProperty("cars")[0].GetProperty("liveryColours")[0].GetProperty("green").GetInt32());
        Assert.Equal(JsonValueKind.Object, message.GetProperty("status").ValueKind);
    }

    [Fact]
    public async Task ConnectionFromTheSameSiteIsAcceptedAsync()
    {
        using IsolatedAppFactory factory = new();
        await using HubConnection connection = Connect(factory, origin: "http://localhost");

        await connection.StartAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HubConnectionState.Connected, connection.State);
    }

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("http://localhost:5173")]
    [InlineData("null")]
    public async Task ConnectionFromAnotherSiteIsRefusedAsync(string origin)
    {
        using IsolatedAppFactory factory = new();
        await using HubConnection connection = Connect(factory, origin);

        HttpRequestException refusal = await Assert.ThrowsAsync<HttpRequestException>(() => connection.StartAsync(TestContext.Current.CancellationToken));

        Assert.Equal(System.Net.HttpStatusCode.Forbidden, refusal.StatusCode);
    }

    private static HubConnection Connect(IsolatedAppFactory factory, string? origin) =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, LiveHub.Path), options =>
            {
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;

                if (origin is not null)
                {
                    options.Headers["Origin"] = origin;
                }
            })
            .Build();

    private static async Task<JsonElement> ReadFirstMessageAsync(HubConnection connection)
    {
        using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        stop.CancelAfter(s_patience);

        await foreach (JsonElement message in connection.StreamAsync<JsonElement>(nameof(LiveHub.StreamLive), stop.Token))
        {
            return message;
        }

        throw new InvalidOperationException("The stream ended without a message");
    }

    private static RunningOrderEntry Entry(int position, PitStatus pitStatus) =>
        new(
            position,
            pitStatus,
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
}
