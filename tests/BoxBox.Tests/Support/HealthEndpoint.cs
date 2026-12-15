using System.Text.Json;
using Xunit;

namespace BoxBox.Tests.Support;

internal static class HealthEndpoint
{
    public static async Task<JsonElement> GetAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(
            new Uri("/health", UriKind.Relative),
            TestContext.Current.CancellationToken);

        Assert.True(response.IsSuccessStatusCode, $"/health returned {response.StatusCode}");
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        await using Stream body = await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: TestContext.Current.CancellationToken);
        return document.RootElement.Clone();
    }

    public static JsonElement GetTelemetryCheck(JsonElement health) =>
        health.GetProperty("checks").GetProperty("telemetry");
}
