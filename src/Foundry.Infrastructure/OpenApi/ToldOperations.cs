using System.Text.Json.Nodes;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>The OpenAPI 3.1 document the operations of another kind of contract are told as: what each is sent as the body of a request, its answer as the body of a response.</summary>
internal static class ToldOperations
{
    internal const string Json = "application/json";

    /// <summary>An operation, answered with a success alone; nothing is sent when <paramref name="sent"/> is none.</summary>
    internal static JsonObject Operation(JsonObject? sent, JsonObject answer, string media)
    {
        var operation = new JsonObject
        {
            ["responses"] = new JsonObject { ["200"] = new JsonObject { ["description"] = "Answer", ["content"] = Content(media, answer) } },
        };
        if (sent is not null)
        {
            operation["requestBody"] = new JsonObject { ["required"] = true, ["content"] = Content(Json, sent) };
        }

        return operation;
    }

    /// <summary>The document of an API: its operations, each by its path, and the schemas they refer to.</summary>
    internal static string Written(string api, string version, IEnumerable<(string Path, JsonObject Operation)> operations, JsonObject components) =>
        new JsonObject
        {
            ["openapi"] = "3.1.0",
            ["info"] = new JsonObject { ["title"] = api, ["version"] = version },
            ["paths"] = new JsonObject(operations.Select(told => KeyValuePair.Create(told.Path, (JsonNode?)new JsonObject { ["post"] = told.Operation }))),
            ["components"] = new JsonObject { ["schemas"] = components },
        }.ToJsonString();

    private static JsonObject Content(string media, JsonObject schema) => new() { [media] = new JsonObject { ["schema"] = schema } };
}
