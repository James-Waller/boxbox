using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using BoxBox.Domain.Changes;
using BoxBox.Telemetry.Listening;
using BoxBox.Telemetry.Recording;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class RunningListener : IAsyncDisposable
{
    private readonly ConcurrentQueue<TelemetryListenerStateChangedEventArgs> _stateChanges = new();

    private readonly ConcurrentQueue<SessionChange> _changes = new();

    private readonly Socket _sender = Network.CreateSender();

    private RunningListener(TelemetryListener listener, RecordingParser parser, ReceiveFaults faults, bool readsChanges)
    {
        Listener = listener;
        Parser = parser;
        Faults = faults;
        Listener.StateChanged += (_, change) => _stateChanges.Enqueue(change);
        Listener.Start();
        Completion = readsChanges ? ReadChangesAsync() : Task.CompletedTask;
    }

    public TelemetryListener Listener { get; }

    public RecordingParser Parser { get; }

    public ReceiveFaults Faults { get; }

    public Task Completion { get; }

    public IReadOnlyList<SessionChange> Changes => [.. _changes];

    public IReadOnlyList<TelemetryListenerState> StateChanges => [.. _stateChanges.Select(change => change.State)];

    public IReadOnlyList<TelemetryListenerStateChangedEventArgs> StateChangesWithErrors => [.. _stateChanges];

    public static RunningListener Start(
        bool listenOnNetwork = false,
        int port = 0,
        int backlogCapacity = TelemetryListenerSettings.DefaultBacklogCapacity,
        TimeSpan? retryInterval = null,
        OpenRecording? openRecording = null,
        int recordingBacklogCapacity = TelemetryListenerSettings.DefaultBacklogCapacity,
        TimeSpan? recordingIdleTimeout = null,
        bool readsChanges = true)
    {
        RecordingParser parser = new();
        ReceiveFaults faults = new();
        TelemetryListenerSettings settings = new()
        {
            Parsers = [parser],
            BacklogCapacity = backlogCapacity,
            RecordingBacklogCapacity = recordingBacklogCapacity,
            RetryInterval = retryInterval ?? TimeSpan.FromMilliseconds(50),
            Receive = faults.Receive,
        };
        TelemetryListener listener = new(
            new TelemetryListenerOptions { Port = port, ListenOnNetwork = listenOnNetwork },
            openRecording ?? new MemoryRecordings().Open,
            recordingIdleTimeout is TimeSpan idleTimeout ? settings with { RecordingIdleTimeout = idleTimeout } : settings);

        return new(listener, parser, faults, readsChanges);
    }

    public static async Task<RunningListener> StartListeningAsync(
        bool listenOnNetwork = false,
        int backlogCapacity = TelemetryListenerSettings.DefaultBacklogCapacity,
        OpenRecording? openRecording = null,
        int recordingBacklogCapacity = TelemetryListenerSettings.DefaultBacklogCapacity,
        TimeSpan? recordingIdleTimeout = null,
        bool readsChanges = true)
    {
        RunningListener running = Start(
            listenOnNetwork,
            backlogCapacity: backlogCapacity,
            openRecording: openRecording,
            recordingBacklogCapacity: recordingBacklogCapacity,
            recordingIdleTimeout: recordingIdleTimeout,
            readsChanges: readsChanges);
        await Wait.UntilAsync(() => running.Listener.State == TelemetryListenerState.Listening);
        return running;
    }

    public void SendTo(IPAddress address, byte[] packet) =>
        _sender.SendTo(packet, new IPEndPoint(address, Listener.Port));

    public void SendToLoopback(byte[] packet) => SendTo(IPAddress.Loopback, packet);

    public void SendAllToLoopback(IEnumerable<byte[]> packets)
    {
        foreach (byte[] packet in packets)
        {
            SendToLoopback(packet);
        }
    }

    public async ValueTask DisposeAsync()
    {
        Parser.Release();
        await Listener.DisposeAsync().AsTask().WaitAsync(Wait.Patience);
        await Completion.WaitAsync(Wait.Patience);
        _sender.Dispose();
        Parser.Dispose();
    }

    private async Task ReadChangesAsync()
    {
        await foreach (SessionChange change in Listener.ReadChangesAsync(CancellationToken.None))
        {
            _changes.Enqueue(change);
        }
    }
}
