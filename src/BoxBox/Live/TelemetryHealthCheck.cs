using BoxBox.Telemetry;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BoxBox.Live;

public sealed class TelemetryHealthCheck(TelemetryListener listener) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        TelemetryCounts counts = listener.Counts;
        Dictionary<string, object> data = new()
        {
            [nameof(TelemetryCounts.Received)] = counts.Received,
            [nameof(TelemetryCounts.Dropped)] = counts.Dropped,
            [nameof(TelemetryCounts.Parsed)] = counts.Parsed,
            [nameof(TelemetryCounts.UnsupportedFormat)] = counts.UnsupportedFormat,
            [nameof(TelemetryCounts.TooShort)] = counts.TooShort,
        };

        HealthCheckResult result = listener.State == TelemetryListenerState.PortBusy
            ? HealthCheckResult.Degraded($"UDP port {listener.Port} is in use by another app", data: data)
            : HealthCheckResult.Healthy(data: data);

        return Task.FromResult(result);
    }
}
