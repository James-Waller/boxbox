using System.Globalization;
using BoxBox.Health;
using BoxBox.Telemetry;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Xunit;

namespace BoxBox.Tests;

public sealed class TelemetryHealthCheckTests
{
    private const int Port = 20777;

    [Theory]
    [InlineData(TelemetryListenerState.PortBusy)]
    [InlineData(TelemetryListenerState.Reopening)]
    public void ListenerThatCantHearTheGameIsDegraded(TelemetryListenerState state)
    {
        HealthCheckResult result = TelemetryHealthCheck.Evaluate(state, Port, default, applyFailedCount: 0);

        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.Contains(Port.ToString(CultureInfo.InvariantCulture), result.Description, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(TelemetryListenerState.Starting)]
    [InlineData(TelemetryListenerState.Listening)]
    [InlineData(TelemetryListenerState.Stopped)]
    public void ListenerThatIsNotFailingIsHealthy(TelemetryListenerState state)
    {
        HealthCheckResult result = TelemetryHealthCheck.Evaluate(state, Port, default, applyFailedCount: 0);

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public void CountsAreReportedWithTheResult()
    {
        TelemetryCounts counts = new(Received: 9, Dropped: 1, Parsed: 3, UnsupportedFormat: 1, TooShort: 0, WrongSize: 2, UnknownValue: 4, ParserError: 1, RecordingDropped: 5, RecordingFailed: 7);

        HealthCheckResult result = TelemetryHealthCheck.Evaluate(TelemetryListenerState.Listening, Port, counts, applyFailedCount: 6);

        Assert.Equal(9L, result.Data[nameof(TelemetryCounts.Received)]);
        Assert.Equal(1L, result.Data[nameof(TelemetryCounts.Dropped)]);
        Assert.Equal(3L, result.Data[nameof(TelemetryCounts.Parsed)]);
        Assert.Equal(1L, result.Data[nameof(TelemetryCounts.UnsupportedFormat)]);
        Assert.Equal(0L, result.Data[nameof(TelemetryCounts.TooShort)]);
        Assert.Equal(2L, result.Data[nameof(TelemetryCounts.WrongSize)]);
        Assert.Equal(4L, result.Data[nameof(TelemetryCounts.UnknownValue)]);
        Assert.Equal(1L, result.Data[nameof(TelemetryCounts.ParserError)]);
        Assert.Equal(5L, result.Data[nameof(TelemetryCounts.RecordingDropped)]);
        Assert.Equal(7L, result.Data[nameof(TelemetryCounts.RecordingFailed)]);
        Assert.Equal(6L, result.Data["ApplyFailed"]);
    }
}
