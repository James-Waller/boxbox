using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using BoxBox.Domain.Updates;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class RunningListener : IAsyncDisposable
{
    private readonly CancellationTokenSource _stopSource = new();

    private readonly ConcurrentQueue<TelemetryListenerStateChangedEventArgs> _stateChanges = new();

    private readonly ConcurrentQueue<SessionUpdate> _updates = new();

    private readonly Socket _sender = Network.CreateSender();

    private RunningListener(TelemetryListener listener, RecordingParser parser, ReceiveFaults faults)
    {
        Listener = listener;
        Parser = parser;
        Faults = faults;
        Listener.StateChanged += (_, change) => _stateChanges.Enqueue(change);
        Completion = ReadUpdatesAsync();
    }

    public TelemetryListener Listener { get; }

    public RecordingParser Parser { get; }

    public ReceiveFaults Faults { get; }

    public Task Completion { get; }

    public IReadOnlyList<SessionUpdate> Updates => [.. _updates];

    public IReadOnlyList<TelemetryListenerState> StateChanges => [.. _stateChanges.Select(change => change.State)];

    public IReadOnlyList<TelemetryListenerStateChangedEventArgs> StateChangesWithErrors => [.. _stateChanges];

    public static RunningListener Start(
        bool listenOnNetwork = false,
        int port = 0,
        int backlogCapacity = TelemetryListener.DefaultBacklogCapacity,
        TimeSpan? retryInterval = null,
        OpenRecording? openRecording = null,
        int recordingBacklogCapacity = TelemetryListener.DefaultBacklogCapacity)
    {
        RecordingParser parser = new();
        ReceiveFaults faults = new();
        TelemetryListenerOptions options = new() { Port = port, ListenOnNetwork = listenOnNetwork };
        TelemetryListener listener = new(
            options,
            [parser],
            backlogCapacity,
            retryInterval ?? TimeSpan.FromMilliseconds(50),
            faults.Receive,
            openRecording,
            recordingBacklogCapacity);

        return new(listener, parser, faults);
    }

    public static async Task<RunningListener> StartListeningAsync(
        bool listenOnNetwork = false,
        int backlogCapacity = TelemetryListener.DefaultBacklogCapacity,
        OpenRecording? openRecording = null,
        int recordingBacklogCapacity = TelemetryListener.DefaultBacklogCapacity)
    {
        RunningListener running = Start(listenOnNetwork, backlogCapacity: backlogCapacity, openRecording: openRecording, recordingBacklogCapacity: recordingBacklogCapacity);
        await Wait.UntilAsync(() => running.Listener.State == TelemetryListenerState.Listening);
        return running;
    }

    private async Task ReadUpdatesAsync()
    {
        await foreach (SessionUpdate update in Listener.ReadUpdatesAsync(_stopSource.Token))
        {
            _updates.Enqueue(update);
        }
    }

    public void SendTo(IPAddress address, byte[] packet) =>
        _sender.SendTo(packet, new IPEndPoint(address, Listener.Port));

    public void SendToLoopback(byte[] packet) => SendTo(IPAddress.Loopback, packet);

    public async ValueTask DisposeAsync()
    {
        Parser.Release();
        await _stopSource.CancelAsync();
        await Completion.WaitAsync(Wait.Patience);
        _stopSource.Dispose();
        _sender.Dispose();
        Parser.Dispose();
    }
}
