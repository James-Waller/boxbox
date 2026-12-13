using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace BoxBox.Telemetry.Tests.Support;

internal sealed class RunningListener : IAsyncDisposable
{
    private readonly CancellationTokenSource _stop = new();

    private readonly ConcurrentQueue<TelemetryListenerState> _stateChanges = new();

    private readonly Socket _sender = Network.CreateSender();

    private RunningListener(TelemetryListener listener, RecordingParser parser)
    {
        Listener = listener;
        Parser = parser;
        Listener.StateChanged += (_, state) => _stateChanges.Enqueue(state);
        Run = Listener.RunAsync(_stop.Token);
    }

    public TelemetryListener Listener { get; }

    public RecordingParser Parser { get; }

    public Task Run { get; }

    public IReadOnlyList<TelemetryListenerState> StateChanges => [.. _stateChanges];

    public static RunningListener Start(
        bool listenOnNetwork = false,
        int port = 0,
        int backlogCapacity = TelemetryListener.DefaultBacklogCapacity,
        TimeSpan? portRetryInterval = null)
    {
        RecordingParser parser = new();
        TelemetryListenerOptions options = new() { Port = port, ListenOnNetwork = listenOnNetwork };
        TelemetryListener listener = new(
            options,
            [parser],
            backlogCapacity,
            portRetryInterval ?? TimeSpan.FromMilliseconds(50));

        return new(listener, parser);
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
        await _stop.CancelAsync();
        await Run.WaitAsync(Wait.Patience);
        _stop.Dispose();
        _sender.Dispose();
        Parser.Dispose();
    }
}
