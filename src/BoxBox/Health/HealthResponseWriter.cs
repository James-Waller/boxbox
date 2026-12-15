using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BoxBox.Health;

internal static class HealthResponseWriter
{
    private static readonly JsonSerializerOptions s_options = new(JsonSerializerDefaults.Web)
    {
        DictionaryKeyPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        HealthResponse response = new(
            report.Status,
            report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new HealthCheckResponse(entry.Value.Status, entry.Value.Description, entry.Value.Data)));

        return context.Response.WriteAsJsonAsync(response, s_options, context.RequestAborted);
    }

    private sealed record HealthResponse(HealthStatus Status, Dictionary<string, HealthCheckResponse> Checks);

    private sealed record HealthCheckResponse(
        HealthStatus Status,
        string? Description,
        IReadOnlyDictionary<string, object> Data);
}
