using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class RunningListener : IAsyncDisposable
{
    private readonly CancellationTokenSource _stopSource = new();

    private readonly ConcurrentQueue<TelemetryListenerStateChangedEventArgs> _stateChanges = new();

    private readonly Socket _sender = Network.CreateSender();

    private RunningListener(TelemetryListener listener, RecordingParser parser, ReceiveFaults faults)
    {
        Listener = listener;
        Parser = parser;
        Faults = faults;
        Listener.StateChanged += (_, change) => _stateChanges.Enqueue(change);
        Completion = Listener.RunAsync(_stopSource.Token);
    }

    public TelemetryListener Listener { get; }

    public RecordingParser Parser { get; }

    public ReceiveFaults Faults { get; }

    public Task Completion { get; }

    public IReadOnlyList<TelemetryListenerState> StateChanges => [.. _stateChanges.Select(change => change.State)];

    public IReadOnlyList<TelemetryListenerStateChangedEventArgs> StateChangesWithErrors => [.. _stateChanges];

    public static RunningListener Start(
        bool listenOnNetwork = false,
        int port = 0,
        int backlogCapacity = TelemetryListener.DefaultBacklogCapacity,
        TimeSpan? retryInterval = null)
    {
        RecordingParser parser = new();
        ReceiveFaults faults = new();
        TelemetryListenerOptions options = new() { Port = port, ListenOnNetwork = listenOnNetwork };
        TelemetryListener listener = new(
            options,
            [parser],
            backlogCapacity,
            retryInterval ?? TimeSpan.FromMilliseconds(50),
            faults.Receive);

        return new(listener, parser, faults);
    }

    public static async Task<RunningListener> StartListeningAsync(bool listenOnNetwork = false, int backlogCapacity = TelemetryListener.DefaultBacklogCapacity)
    {
        RunningListener running = Start(listenOnNetwork, backlogCapacity: backlogCapacity);
        await Wait.UntilAsync(() => running.Listener.State == TelemetryListenerState.Listening);
        return running;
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
