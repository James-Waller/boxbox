using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;
using BoxBox.Feed;
using Microsoft.AspNetCore.SignalR;

JsonHubProtocolOptions hubOptions = new();
LiveJson.Configure(hubOptions);

JsonSerializerOptions options = new(hubOptions.PayloadSerializerOptions)
{
    TypeInfoResolver = hubOptions.PayloadSerializerOptions.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver(),
};

JsonSchemaExporterOptions exporterOptions = new()
{
    TreatNullObliviousAsNonNullable = true,
    TransformSchemaNode = DescribeType,
};

JsonNode schema = options.GetJsonSchemaAsNode(typeof(LiveMessage), exporterOptions);
Console.Out.Write(schema.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

static JsonNode DescribeType(JsonSchemaExporterContext context, JsonNode schema)
{
    Type type = Nullable.GetUnderlyingType(context.TypeInfo.Type) ?? context.TypeInfo.Type;

    if (schema is not JsonObject typeSchema || (context.TypeInfo.Kind != JsonTypeInfoKind.Object && !type.IsEnum))
    {
        return schema;
    }

    if (typeSchema["properties"] is JsonObject properties)
    {
        typeSchema["required"] = new JsonArray([.. properties.Select(property => JsonValue.Create(property.Key))]);
    }

    bool isNullable = RemoveNull(typeSchema);
    typeSchema.Insert(0, "title", type.Name);

    return isNullable ? new JsonObject { ["anyOf"] = new JsonArray(typeSchema, new JsonObject { ["type"] = "null" }) } : typeSchema;
}

static bool RemoveNull(JsonObject typeSchema)
{
    if (typeSchema["type"] is JsonArray types && types.FirstOrDefault(kind => kind?.GetValue<string>() == "null") is { } nullType)
    {
        types.Remove(nullType);
        typeSchema["type"] = types.Single()?.DeepClone();
        return true;
    }

    if (typeSchema["enum"] is JsonArray values && values.Contains(null))
    {
        values.Remove(null);
        return true;
    }

    return false;
}
