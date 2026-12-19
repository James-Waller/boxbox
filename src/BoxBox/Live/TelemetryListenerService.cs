using BoxBox.Telemetry;

namespace BoxBox.Live;

internal sealed class TelemetryListenerService(TelemetryListener listener) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        listener.Start();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => listener.DisposeAsync().AsTask();
}
