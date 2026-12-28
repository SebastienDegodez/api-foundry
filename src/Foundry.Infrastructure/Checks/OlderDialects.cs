using System.Text.Json;
using System.Text.Json.Nodes;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// What draft 7 of JSON Schema and OpenAPI 3.0 write otherwise than draft 2020-12, in which a schema is judged: a list of
/// <c>items</c>, <c>nullable</c>, and an exclusive bound told by a boolean.
/// </summary>
internal static class OlderDialects
{
    internal static void Translate(JsonObject schema)
    {
        if (schema["items"] is JsonArray)
        {
            Rename(schema, "items", "prefixItems");
            Rename(schema, "additionalItems", "items");
        }

        if (IsTrue(schema["nullable"]) && schema["type"] is JsonValue type)
        {
            schema["type"] = new JsonArray(type.DeepClone(), "null");
        }

        Bound(schema, "minimum", "exclusiveMinimum");
        Bound(schema, "maximum", "exclusiveMaximum");
    }

    private static void Bound(JsonObject schema, string bound, string exclusive)
    {
        if (schema[exclusive]?.GetValueKind() is not (JsonValueKind.True or JsonValueKind.False))
        {
            return;
        }

        var excluded = IsTrue(schema[exclusive]);
        schema.Remove(exclusive);
        if (excluded)
        {
            Rename(schema, bound, exclusive);
        }
    }

    private static void Rename(JsonObject schema, string from, string to)
    {
        if (schema[from] is { } value)
        {
            schema.Remove(from);
            schema[to] = value;
        }
    }

    private static bool IsTrue(JsonNode? node) => node?.GetValueKind() is JsonValueKind.True;
}
