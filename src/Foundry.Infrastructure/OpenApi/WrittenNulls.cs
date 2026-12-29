using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>The nulls the author of a contract wrote: the OpenAPI parser replaces each, however deep it is, by a text of its own.</summary>
internal static class WrittenNulls
{
    /// <summary>A copy of the value with its nulls.</summary>
    internal static JsonNode? In(JsonNode? value) => value switch
    {
        null => null,
        _ when JsonNullSentinel.IsJsonNullSentinel(value) => null,
        JsonObject fields => new JsonObject(fields.Select(field => KeyValuePair.Create(field.Key, In(field.Value)))),
        JsonArray items => new JsonArray([.. items.Select(In)]),
        _ => value.DeepClone(),
    };
}
