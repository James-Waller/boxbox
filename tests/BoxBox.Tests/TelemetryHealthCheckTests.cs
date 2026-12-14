using System.Globalization;
using BoxBox.Live;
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
        HealthCheckResult result = TelemetryHealthCheck.Evaluate(state, Port, default);

        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.Contains(Port.ToString(CultureInfo.InvariantCulture), result.Description, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(TelemetryListenerState.Starting)]
    [InlineData(TelemetryListenerState.Listening)]
    [InlineData(TelemetryListenerState.Stopped)]
    public void ListenerThatIsNotFailingIsHealthy(TelemetryListenerState state)
    {
        HealthCheckResult result = TelemetryHealthCheck.Evaluate(state, Port, default);

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public void CountsAreReportedWithTheResult()
    {
        TelemetryCounts counts = new(Received: 5, Dropped: 1, Parsed: 3, UnsupportedFormat: 1, TooShort: 0);

        HealthCheckResult result = TelemetryHealthCheck.Evaluate(TelemetryListenerState.Listening, Port, counts);

        Assert.Equal(5L, result.Data[nameof(TelemetryCounts.Received)]);
        Assert.Equal(1L, result.Data[nameof(TelemetryCounts.Dropped)]);
        Assert.Equal(3L, result.Data[nameof(TelemetryCounts.Parsed)]);
        Assert.Equal(1L, result.Data[nameof(TelemetryCounts.UnsupportedFormat)]);
        Assert.Equal(0L, result.Data[nameof(TelemetryCounts.TooShort)]);
    }
}
