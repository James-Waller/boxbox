using System.Net;
using System.Net.Sockets;
using BoxBox.Domain.Updates;
using BoxBox.Telemetry.Testing;
using BoxBox.Telemetry.Tests.Support;
using Xunit;

namespace BoxBox.Telemetry.Tests;

public sealed class SessionRecorderTests
{
    private const ulong FirstSessionUid = 0x1111;

    private const ulong SecondSessionUid = 0x2222;

    [Fact]
    public async Task EveryPacketIsRecordedWhileTheLiveLoopIsHeldAsync()
    {
        MemoryRecordings recordings = new();
        byte[][] packets = [.. Enumerable.Range(0, 20).Select(frame => Packet(FirstSessionUid, frame))];

        await using (RunningListener running = await RunningListener.StartListeningAsync(backlogCapacity: 2, openRecording: recordings.Open))
        {
            running.Parser.Hold();
            SendAll(running, packets);
            await Wait.UntilAsync(() => running.Listener.Counts.Received == packets.Length);
            Assert.True(running.Listener.Counts.Dropped > 0);
        }

        Assert.Equal(packets, await Assert.Single(recordings.TakeFiles()).ReadPacketDataAsync());
    }

    [Fact]
    public async Task NewSessionStartsANewRecordingAtThePacketLiveStartsItEvenWhenLiveDropsThatPacketAsync()
    {
        MemoryRecordings recordings = new();
        byte[] first = Packet(FirstSessionUid, 0);
        byte[][] second = [.. Enumerable.Range(1, 4).Select(frame => Packet(SecondSessionUid, frame))];
        IReadOnlyList<SessionUpdate> updates;

        await using (RunningListener running = await RunningListener.StartListeningAsync(backlogCapacity: 2, openRecording: recordings.Open))
        {
            running.Parser.Hold();
            running.SendToLoopback(first);
            await Wait.UntilAsync(() => running.Parser.Packets.Count == 1);
            SendAll(running, second);
            await Wait.UntilAsync(() => running.Listener.Counts.Received == 5);
            running.Parser.Release();
            await Wait.UntilAsync(() => running.Updates.Count == 5);
            updates = running.Updates;
            Assert.Equal(2, running.Listener.Counts.Dropped);
        }

        Assert.Equal([new SessionStartedUpdate(FirstSessionUid), new SessionStartedUpdate(SecondSessionUid)], updates.OfType<SessionStartedUpdate>());
        IReadOnlyList<RecordingFiles> files = recordings.TakeFiles();
        Assert.Equal(2, files.Count);
        Assert.Equal([first], await files[0].ReadPacketDataAsync());
        Assert.Equal(second, await files[1].ReadPacketDataAsync());
    }

    [Fact]
    public async Task PacketsWithoutASessionJoinTheOpenRecordingButNeverStartOneAsync()
    {
        MemoryRecordings recordings = new();
        byte[] tooShort = [0x01];
        byte[] unsupported = SpecPacketBuilder.BuildPacket(new() { PacketFormat = 2025, SessionUid = SecondSessionUid }, 100);
        byte[] session = Packet(FirstSessionUid, 0);

        await using (RunningListener running = await RunningListener.StartListeningAsync(openRecording: recordings.Open))
        {
            SendAll(running, [tooShort, unsupported, session, tooShort, unsupported]);
            await Wait.UntilAsync(() => running.Listener.Counts.Received == 5);
        }

        RecordingFiles files = Assert.Single(recordings.TakeFiles());
        Assert.Equal([session, tooShort, unsupported], await files.ReadPacketDataAsync());
        byte[] unsupportedWithoutIdentity = (await files.ReadPacketDataAsync(withIdentity: false))[2];
        Assert.Equal(unsupported[..sizeof(ushort)], unsupportedWithoutIdentity[..sizeof(ushort)]);
        Assert.All(unsupportedWithoutIdentity[sizeof(ushort)..], value => Assert.Equal(0, value));
    }

    [Fact]
    public async Task PacketWhoseParserFailsIsStillRecordedAsync()
    {
        MemoryRecordings recordings = new();
        byte[] packet = Packet(FirstSessionUid, 0);
        StubParser failingParser = new(_ => throw new InvalidOperationException("The parser failed"));
        TelemetryListener listener = new(new() { Port = 0 }, [failingParser], TelemetryListener.DefaultBacklogCapacity, TimeSpan.FromMilliseconds(50), static (socket, buffer) => buffer[..socket.Receive(buffer)], recordings.Open);

        using (CancellationTokenSource stopSource = new())
        {
            Task reading = ReadAllAsync(listener, stopSource.Token);
            await Wait.UntilAsync(() => listener.State == TelemetryListenerState.Listening);
            using Socket sender = Network.CreateSender();
            sender.SendTo(packet, new IPEndPoint(IPAddress.Loopback, listener.Port));
            await Wait.UntilAsync(() => listener.Counts.ParserError == 1);
            await stopSource.CancelAsync();
            await reading.WaitAsync(Wait.Patience, TestContext.Current.CancellationToken);
        }

        Assert.Equal([packet], await Assert.Single(recordings.TakeFiles()).ReadPacketDataAsync());
    }

    [Fact]
    public async Task SlowDiskDropsAndCountsPacketsWithoutSlowingTheLiveLoopAsync()
    {
        using ManualResetEventSlim diskGate = new(initialState: false);
        MemoryRecordings recordings = new(() => new StallingStream(diskGate));
        byte[][] packets = [.. Enumerable.Range(0, 20).Select(frame => Packet(FirstSessionUid, frame))];

        await using RunningListener running = await RunningListener.StartListeningAsync(openRecording: recordings.Open, recordingBacklogCapacity: 4);

        SendAll(running, packets);

        await Wait.UntilAsync(() => running.Parser.Packets.Count == packets.Length);
        await Wait.UntilAsync(() => running.Listener.Counts.RecordingDropped > 0);
        Assert.Equal(packets.Length, running.Listener.Counts.Parsed);
        diskGate.Set();
    }

    [Fact]
    public async Task RecordingThatCannotBeOpenedCountsItsPacketsAndTheNextSessionRecordsAgainAsync()
    {
        MemoryRecordings recordings = new();
        int openCount = 0;
        RecordingStreams OpenAfterAFailure() => Interlocked.Increment(ref openCount) == 1 ? throw new IOException("The disk is full") : recordings.Open();
        byte[] second = Packet(SecondSessionUid, 2);

        await using (RunningListener running = await RunningListener.StartListeningAsync(openRecording: OpenAfterAFailure))
        {
            SendAll(running, [Packet(FirstSessionUid, 0), Packet(FirstSessionUid, 1), second]);
            await Wait.UntilAsync(() => running.Parser.Packets.Count == 3);
            await Wait.UntilAsync(() => running.Listener.Counts.RecordingFailed == 2);
        }

        Assert.Equal([second], await Assert.Single(recordings.TakeFiles()).ReadPacketDataAsync());
    }

    [Fact]
    public async Task DiskFillingPartWayThroughEndsTheRecordingAndTheLiveLoopCarriesOnAsync()
    {
        const int HeaderAndSomeOfTheBody = 4_096;
        MemoryRecordings recordings = new(() => new FailingStream(HeaderAndSomeOfTheBody));
        Random random = new(24);
        byte[][] packets = [.. Enumerable.Range(0, 300).Select(frame => RandomPacket(random, frame))];

        await using RunningListener running = await RunningListener.StartListeningAsync(openRecording: recordings.Open);

        SendAll(running, packets);

        await Wait.UntilAsync(() => running.Parser.Packets.Count == packets.Length);
        await Wait.UntilAsync(() => running.Listener.Counts.RecordingFailed > 0);
        Assert.Equal(1, recordings.OpenedCount);
    }

    private static byte[] Packet(ulong sessionUid, int frame) =>
        SpecPacketBuilder.BuildPacket(new() { SessionUid = sessionUid, FrameIdentifier = (uint)frame }, 1399);

    private static byte[] RandomPacket(Random random, int frame)
    {
        byte[] packet = Packet(FirstSessionUid, frame);
        random.NextBytes(packet.AsSpan(SpecPacketBuilder.HeaderSizeBytesFromSpecFieldTable));
        return packet;
    }

    private static void SendAll(RunningListener running, IEnumerable<byte[]> packets)
    {
        foreach (byte[] packet in packets)
        {
            running.SendToLoopback(packet);
        }
    }

    private static async Task ReadAllAsync(TelemetryListener listener, CancellationToken cancellationToken)
    {
        await foreach (SessionUpdate _ in listener.ReadUpdatesAsync(cancellationToken))
        {
        }
    }
}
