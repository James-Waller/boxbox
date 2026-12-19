using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using BoxBox.Domain.Changes;
using BoxBox.Telemetry.Testing;
using BoxBox.Telemetry.Tests.Support;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class TelemetryListenerTests
{
    private static readonly byte[] s_firstPacket = SpecPacketBuilder.BuildHeader(new() { FrameIdentifier = 1 });

    private static readonly byte[] s_secondPacket = SpecPacketBuilder.BuildHeader(new() { FrameIdentifier = 2 });

    [Fact]
    public async Task ReceivesEveryPacketSentToLoopbackInOrderAsync()
    {
        await using RunningListener running = await RunningListener.StartListeningAsync();
        byte[][] packets = [.. Enumerable.Range(0, 3).Select(frame => SpecPacketBuilder.BuildPacket(new() { FrameIdentifier = (uint)frame }, 1399))];

        foreach (byte[] packet in packets)
        {
            running.SendToLoopback(packet);
        }

        await Wait.UntilAsync(() => running.Parser.Packets.Count == packets.Length);
        Assert.Equal(packets, running.Parser.Packets);
        Assert.Equal(new TelemetryCounts(Received: 3, Dropped: 0, Parsed: 3, UnsupportedFormat: 0, TooShort: 0, WrongSize: 0, UnknownValue: 0, ParserError: 0, RecordingDropped: 0, RecordingFailed: 0), running.Listener.Counts);
        await Wait.UntilAsync(() => running.Changes.Count == packets.Length + 1);
        Assert.Equal<SessionChange>([new SessionStart(0), new RecordedUpdate(1), new RecordedUpdate(2), new RecordedUpdate(3)], running.Changes);
    }

    [Fact]
    public async Task EachNewSessionIsAnnouncedBeforeItsFirstUpdateAsync()
    {
        await using RunningListener running = await RunningListener.StartListeningAsync();

        running.SendToLoopback(SpecPacketBuilder.BuildHeader(new() { SessionUid = 1 }));
        running.SendToLoopback(SpecPacketBuilder.BuildHeader(new() { SessionUid = 1 }));
        running.SendToLoopback(SpecPacketBuilder.BuildHeader(new() { SessionUid = 2 }));

        await Wait.UntilAsync(() => running.Changes.Count == 5);
        Assert.Equal<SessionChange>(
            [new SessionStart(1), new RecordedUpdate(1), new RecordedUpdate(2), new SessionStart(2), new RecordedUpdate(3)],
            running.Changes);
    }

    [Fact]
    public async Task LoopbackModeIgnoresPacketsSentToThePcsNetworkAddressAsync()
    {
        IPAddress lanAddress = RequireLanAddress();
        await using RunningListener running = await RunningListener.StartListeningAsync(listenOnNetwork: false);

        running.SendTo(lanAddress, s_firstPacket);
        running.SendToLoopback(s_secondPacket);

        await Wait.UntilAsync(() => running.Parser.Packets.Count >= 1);
        Assert.Equal(s_secondPacket, running.Parser.Packets[0]);
    }

    [Fact]
    public async Task NetworkModeReceivesPacketsSentToThePcsNetworkAddressAsync()
    {
        IPAddress lanAddress = RequireLanAddress();
        await using RunningListener running = await RunningListener.StartListeningAsync(listenOnNetwork: true);

        running.SendTo(lanAddress, s_firstPacket);
        running.SendToLoopback(s_secondPacket);

        await Wait.UntilAsync(() => running.Parser.Packets.Count == 2);
        Assert.Equal([s_firstPacket, s_secondPacket], running.Parser.Packets);
    }

    [Fact]
    public async Task LoopbackModeIgnoresBroadcastsAsync()
    {
        await using RunningListener running = await RunningListener.StartListeningAsync(listenOnNetwork: false);

        Broadcast(running.Listener.Port, s_firstPacket);
        running.SendToLoopback(s_secondPacket);

        await Wait.UntilAsync(() => running.Parser.Packets.Count >= 1);
        Assert.Equal(s_secondPacket, running.Parser.Packets[0]);
    }

    [Fact]
    public async Task NetworkModeReceivesBroadcastsAsync()
    {
        await using RunningListener running = await RunningListener.StartListeningAsync(listenOnNetwork: true);

        Broadcast(running.Listener.Port, s_firstPacket);

        await Wait.UntilAsync(() => running.Parser.Packets.Count == 1);
        Assert.Equal(s_firstPacket, running.Parser.Packets[0]);
    }

    [Fact]
    public async Task BusyPortIsReportedThenListenedOnOnceFreeAsync()
    {
        using Socket holder = Network.HoldPort(IPAddress.Loopback);
        int port = Network.GetLocalPort(holder);
        await using RunningListener running = RunningListener.Start(port: port);

        await Wait.UntilAsync(() => running.Listener.State == TelemetryListenerState.PortBusy);
        Assert.Equal(port, running.Listener.Port);

        holder.Dispose();
        await Wait.UntilAsync(() => running.Listener.State == TelemetryListenerState.Listening);
        running.SendToLoopback(s_firstPacket);

        await Wait.UntilAsync(() => running.Parser.Packets.Count == 1);
        Assert.Equal([TelemetryListenerState.PortBusy, TelemetryListenerState.Listening], running.StateChanges);
    }

    [Fact]
    public async Task PortHeldOnAnotherAddressIsReportedBusyThenListenedOnOnceFreeAsync()
    {
        IPAddress lanAddress = RequireLanAddress();
        using Socket holder = Network.HoldPort(lanAddress);
        await using RunningListener running = RunningListener.Start(port: Network.GetLocalPort(holder));

        await Wait.UntilAsync(() => running.Listener.State != TelemetryListenerState.Starting);
        Assert.Equal(TelemetryListenerState.PortBusy, running.Listener.State);

        holder.Dispose();
        await Wait.UntilAsync(() => running.Listener.State == TelemetryListenerState.Listening);
        running.SendToLoopback(s_firstPacket);

        await Wait.UntilAsync(() => running.Parser.Packets.Count == 1);
        Assert.Equal([TelemetryListenerState.PortBusy, TelemetryListenerState.Listening], running.StateChanges);
    }

    [Fact]
    public async Task PortHeldOnEveryAddressIsReportedBusyAsync()
    {
        using Socket holder = Network.HoldPort(IPAddress.Any);
        await using RunningListener running = RunningListener.Start(port: Network.GetLocalPort(holder));

        await Wait.UntilAsync(() => running.Listener.State != TelemetryListenerState.Starting);

        Assert.Equal(TelemetryListenerState.PortBusy, running.Listener.State);
    }

    [Fact]
    public async Task ReceiveErrorReopensThePortAndKeepsReceivingAsync()
    {
        byte[] lostWithTheError = SpecPacketBuilder.BuildHeader(new() { FrameIdentifier = 3 });
        await using RunningListener running = await RunningListener.StartListeningAsync();
        running.SendToLoopback(s_firstPacket);
        await Wait.UntilAsync(() => running.Parser.Packets.Count == 1);

        running.Faults.FailNextReceive();
        running.SendToLoopback(lostWithTheError);
        await Wait.UntilAsync(() => running.StateChanges.Count == 3);
        running.SendToLoopback(s_secondPacket);

        await Wait.UntilAsync(() => running.Parser.Packets.Count == 2);
        Assert.Equal([s_firstPacket, s_secondPacket], running.Parser.Packets);
        Assert.Equal(
            [TelemetryListenerState.Listening, TelemetryListenerState.Reopening, TelemetryListenerState.Listening],
            running.StateChanges);
        SocketException error = Assert.IsType<SocketException>(running.StateChangesWithErrors[1].Error);
        Assert.Equal(SocketError.ConnectionReset, error.SocketErrorCode);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    public async Task KeepsUpWithTheGamesFastestSendRateWhileProcessingIsHeldAsync(int framesPerSecond)
    {
        IReadOnlyList<ScheduledPacket> schedule = GameTraffic.CreateSchedule(framesPerSecond, TimeSpan.FromSeconds(2));
        await using RunningListener running = await RunningListener.StartListeningAsync();
        running.Parser.Hold();

        SendOnSchedule(running, schedule);

        await Wait.UntilAsync(() => running.Listener.Counts.Received == schedule.Count);
        await Wait.UntilAsync(() => running.Parser.Packets.Count == 1);
        Assert.Equal(new TelemetryCounts(Received: schedule.Count, Dropped: 0, Parsed: 0, UnsupportedFormat: 0, TooShort: 0, WrongSize: 0, UnknownValue: 0, ParserError: 0, RecordingDropped: 0, RecordingFailed: 0), running.Listener.Counts);

        running.Parser.Release();

        await Wait.UntilAsync(() => running.Parser.Packets.Count == schedule.Count);
        Assert.Equal(schedule.Select(packet => packet.Data), running.Parser.Packets);
    }

    [Fact]
    public async Task FullBacklogDropsOldestPacketsAndCountsThemAsync()
    {
        const int BacklogCapacity = 4;
        byte[][] packets = [.. Enumerable.Range(0, 10).Select(frame => SpecPacketBuilder.BuildHeader(new() { FrameIdentifier = (uint)frame }))];
        await using RunningListener running = await RunningListener.StartListeningAsync(backlogCapacity: BacklogCapacity);
        running.Parser.Hold();

        running.SendToLoopback(packets[0]);
        await Wait.UntilAsync(() => running.Parser.Packets.Count == 1);
        foreach (byte[] packet in packets.Skip(1))
        {
            running.SendToLoopback(packet);
        }

        await Wait.UntilAsync(() => running.Listener.Counts.Received == packets.Length);
        Assert.Equal(packets.Length - 1 - BacklogCapacity, running.Listener.Counts.Dropped);

        running.Parser.Release();

        await Wait.UntilAsync(() => running.Parser.Packets.Count == 1 + BacklogCapacity);
        Assert.Equal([packets[0], .. packets.TakeLast(BacklogCapacity)], running.Parser.Packets);
    }

    [Fact]
    public async Task DisposingStopsListeningAndFreesThePortAsync()
    {
        RunningListener running = await RunningListener.StartListeningAsync();
        int port = running.Listener.Port;

        await running.DisposeAsync();

        Assert.True(running.Completion.IsCompletedSuccessfully);
        Assert.Equal(TelemetryListenerState.Stopped, running.Listener.State);
        using Socket rebound = Network.CreateSender();
        rebound.Bind(new IPEndPoint(IPAddress.Loopback, port));
    }

    [Fact]
    public async Task DisposingWhileWaitingToRetryABusyPortStopsPromptlyAsync()
    {
        using Socket holder = Network.HoldPort(IPAddress.Loopback);
        RunningListener running = RunningListener.Start(port: Network.GetLocalPort(holder), retryInterval: Timeout.InfiniteTimeSpan);
        await Wait.UntilAsync(() => running.Listener.State == TelemetryListenerState.PortBusy);

        await running.DisposeAsync();

        Assert.True(running.Completion.IsCompletedSuccessfully);
        Assert.Equal(TelemetryListenerState.Stopped, running.Listener.State);
    }

    [Fact]
    public async Task DisposingWhileWaitingToReopenAfterAReceiveErrorStopsPromptlyAsync()
    {
        RunningListener running = RunningListener.Start(retryInterval: Timeout.InfiniteTimeSpan);
        await Wait.UntilAsync(() => running.Listener.State == TelemetryListenerState.Listening);
        running.Faults.FailNextReceive();
        running.SendToLoopback(s_firstPacket);
        await Wait.UntilAsync(() => running.Listener.State == TelemetryListenerState.Reopening);

        await running.DisposeAsync();

        Assert.True(running.Completion.IsCompletedSuccessfully);
        Assert.Equal(TelemetryListenerState.Stopped, running.Listener.State);
    }

    [Fact]
    public async Task StartingTwiceIsRefusedAsync()
    {
        await using RunningListener running = await RunningListener.StartListeningAsync();

        Assert.Throws<InvalidOperationException>(running.Listener.Start);
    }

    [Fact]
    public async Task StartingAfterDisposingIsRefusedAsync()
    {
        TelemetryListener listener = new(new TelemetryListenerOptions { Port = 0 }, new MemoryRecordings().Open, new());

        await listener.DisposeAsync();

        Assert.Throws<ObjectDisposedException>(listener.Start);
    }

    [Fact]
    public async Task ReadingChangesWhileTheyAreAlreadyBeingReadIsRefusedAsync()
    {
        await using RunningListener running = await RunningListener.StartListeningAsync();
        await using IAsyncEnumerator<SessionChange> secondReader = running.Listener.ReadChangesAsync(TestContext.Current.CancellationToken).GetAsyncEnumerator(TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await secondReader.MoveNextAsync());
    }

    [Fact]
    public async Task CancellingTheReadEndsItAndChangesCanBeReadAgainAsync()
    {
        await using RunningListener running = await RunningListener.StartListeningAsync(readsChanges: false);
        using CancellationTokenSource stopSource = new();
        Task<List<SessionChange>> firstRead = running.Listener.ReadChangesAsync(stopSource.Token).ToListAsync(TestContext.Current.CancellationToken).AsTask();

        await stopSource.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => firstRead.WaitAsync(Wait.Patience, TestContext.Current.CancellationToken));
        running.SendToLoopback(s_firstPacket);

        await using IAsyncEnumerator<SessionChange> secondRead = running.Listener.ReadChangesAsync(TestContext.Current.CancellationToken).GetAsyncEnumerator(TestContext.Current.CancellationToken);
        Assert.True(await secondRead.MoveNextAsync());
        Assert.Equal(new SessionStart(0), secondRead.Current);
        Assert.Equal(TelemetryListenerState.Listening, running.Listener.State);
    }

    [Fact]
    public async Task FailedReadIsRaisedAsReadFailedAsync()
    {
        await using RunningListener running = await RunningListener.StartListeningAsync();
        ConcurrentQueue<ReadFailedEventArgs> failures = new();
        running.Listener.ReadFailed += (_, failure) => failures.Enqueue(failure);

        running.SendToLoopback(SpecPacketBuilder.BuildHeader(new() { PacketFormat = 2025 }));

        await Wait.UntilAsync(() => !failures.IsEmpty);
        Assert.Equal(ReadFailure.UnsupportedFormat, Assert.Single(failures).Failure);
        Assert.Equal(1, running.Listener.Counts.UnsupportedFormat);
    }

    private static IPAddress RequireLanAddress()
    {
        IPAddress? lanAddress = Network.FindLanAddress();
        Assert.SkipWhen(lanAddress is null, "This machine has no network address other than loopback");
        return lanAddress;
    }

    private static void Broadcast(int port, byte[] packet)
    {
        using Socket sender = Network.CreateSender();
        sender.EnableBroadcast = true;

        try
        {
            sender.SendTo(packet, new IPEndPoint(IPAddress.Broadcast, port));
        }
        catch (SocketException exception)
        {
            Assert.Skip($"This machine can't send broadcasts: {exception.SocketErrorCode}");
        }
    }

    private static void SendOnSchedule(RunningListener running, IReadOnlyList<ScheduledPacket> schedule)
    {
        Stopwatch clock = Stopwatch.StartNew();

        foreach (ScheduledPacket packet in schedule)
        {
            TimeSpan wait = packet.DueAt - clock.Elapsed;

            if (wait > TimeSpan.Zero)
            {
                Thread.Sleep(wait);
            }

            running.SendToLoopback(packet.Data);
        }
    }
}
