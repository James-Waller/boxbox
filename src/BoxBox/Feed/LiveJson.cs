using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;

namespace BoxBox.Feed;

internal static class LiveJson
{
    public static void Configure(JsonHubProtocolOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.PayloadSerializerOptions.RespectNullableAnnotations = true;
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    }
}
