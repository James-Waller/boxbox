using BoxBox.Live;
using BoxBox.Telemetry;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BoxBox.Health;

internal sealed class TelemetryHealthCheck(TelemetryListener listener, LiveLoopService liveLoop) : IHealthCheck
{
    private const string ApplyFailed = nameof(ApplyFailed);

    public static HealthCheckResult Evaluate(TelemetryListenerState state, int port, TelemetryCounts counts, long applyFailedCount)
    {
        Dictionary<string, object> data = ToData(counts, applyFailedCount);

        return state switch
        {
            TelemetryListenerState.PortBusy => HealthCheckResult.Degraded($"UDP port {port} is in use by another app", data: data),
            TelemetryListenerState.Reopening => HealthCheckResult.Degraded($"Reopening UDP port {port} after a receive error", data: data),
            TelemetryListenerState.Starting or TelemetryListenerState.Listening or TelemetryListenerState.Stopped => HealthCheckResult.Healthy(data: data),
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, null),
        };
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(Evaluate(listener.State, listener.Port, listener.Counts, liveLoop.ApplyFailedCount));

    private static Dictionary<string, object> ToData(TelemetryCounts counts, long applyFailedCount) =>
        new()
        {
            [nameof(TelemetryCounts.Received)] = counts.Received,
            [nameof(TelemetryCounts.Dropped)] = counts.Dropped,
            [nameof(TelemetryCounts.Parsed)] = counts.Parsed,
            [nameof(TelemetryCounts.UnsupportedFormat)] = counts.UnsupportedFormat,
            [nameof(TelemetryCounts.TooShort)] = counts.TooShort,
            [nameof(TelemetryCounts.WrongSize)] = counts.WrongSize,
            [nameof(TelemetryCounts.UnknownValue)] = counts.UnknownValue,
            [nameof(TelemetryCounts.ParserError)] = counts.ParserError,
            [nameof(TelemetryCounts.RecordingDropped)] = counts.RecordingDropped,
            [nameof(TelemetryCounts.RecordingFailed)] = counts.RecordingFailed,
            [ApplyFailed] = applyFailedCount,
        };
}
