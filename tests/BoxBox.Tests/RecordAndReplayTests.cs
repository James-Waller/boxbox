using System.Net;
using System.Net.Sockets;
using BoxBox.Domain.Changes;
using BoxBox.Domain.Models;
using BoxBox.Live;
using BoxBox.Telemetry;
using BoxBox.Telemetry.Recording;
using BoxBox.Telemetry.Replaying;
using BoxBox.Telemetry.Testing;
using BoxBox.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BoxBox.Tests;

public sealed class RecordAndReplayTests
{
    private const ulong LiveSessionUid = 0x0123_4567_89AB_CDEF;

    private static readonly TimeSpan s_patience = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task ReplayingARecordingIntoTheSessionStoreRebuildsTheLiveSessionAsync()
    {
        using IsolatedAppFactory factory = new();
        Session live = await RecordARaceAsync(factory);

        Session replayed = await ReplayAsync(Assert.Single(factory.RecordingFolders), withIdentity: true);

        Assert.Equal(live.SessionId, replayed.SessionId);
        Assert.Equal(live.Cars, replayed.Cars);
    }

    [Fact]
    public async Task ReplayingARecordingWithoutItsIdentityFileLeavesNamesEmptyAsync()
    {
        using IsolatedAppFactory factory = new();
        Session live = await RecordARaceAsync(factory);

        Session replayed = await ReplayAsync(Assert.Single(factory.RecordingFolders), withIdentity: false);

        Assert.All(replayed.Cars, car => Assert.Null(car.Driver?.Name));
        Assert.Equal(live.Cars.Select(car => car with { Driver = car.Driver is null ? null : car.Driver with { Name = null } }), replayed.Cars);
    }

    private static async Task<Session> RecordARaceAsync(IsolatedAppFactory factory)
    {
        TelemetryListener listener = factory.Services.GetRequiredService<TelemetryListener>();
        SessionStore store = factory.Services.GetRequiredService<SessionStore>();
        await WaitUntilAsync(() => listener.State == TelemetryListenerState.Listening);
        HeaderFields header = new() { SessionUid = LiveSessionUid };

        using (Socket sender = new(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
        {
            IPEndPoint telemetryPort = new(IPAddress.Loopback, listener.Port);
            sender.SendTo(SpecPacketBuilder.BuildLapData(header, [new() { CarPosition = 2, CurrentLapNum = 5 }, new() { CarPosition = 1, CurrentLapNum = 6 }]), telemetryPort);
            sender.SendTo(SpecPacketBuilder.BuildParticipants(header, numActiveCars: 2, [new() { Name = "Alex Testdriver", TeamId = 3 }, new() { Name = "Sam Placeholder", TeamId = 8 }]), telemetryPort);
        }

        await WaitUntilAsync(() => store.Current?.Cars is [_, { Driver: not null }, ..]);
        await factory.Services.GetRequiredService<LiveLoopService>().StopAsync(TestContext.Current.CancellationToken);
        await listener.DisposeAsync();

        return store.Current!;
    }

    private static async Task<Session> ReplayAsync(string folder, bool withIdentity)
    {
        using TelemetryReplay replay = withIdentity
            ? TelemetryReplay.Open(folder)
            : new TelemetryReplay(File.OpenRead(Path.Combine(folder, RecordingFileNames.Telemetry)), null);
        SessionStore store = new();

        await foreach (SessionChange change in replay.ReadChangesAsync(ReplayPace.AsFastAsPossible, TestContext.Current.CancellationToken))
        {
            store.Apply(change);
        }

        return store.Current!;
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
}
