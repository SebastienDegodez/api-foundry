using System.Text.Json;
using System.Text.Json.Nodes;

namespace Foundry.UnitTest.GrpcMocks;

/// <summary>
/// A gRPC service as a real Microcks (1.16.0) gives it with <c>?messages=true</c>: each method with how it chooses its answers, and its examples. An
/// example a method chooses by its fields has the criteria its import gives it: the fields the rules name, as the example writes them.
/// </summary>
internal sealed class HeldGrpc
{
    private readonly Dictionary<string, (string? Dispatcher, string? Rules)> methods = [];
    private readonly List<(string Method, string Name, string? Request, string? Response, string Status, string? Criteria)> examples = [];

    public IReadOnlyList<string> Methods() => [.. methods.Keys];

    public HeldGrpc Dispatch(string method, string? dispatcher, string? rules)
    {
        methods[method] = (dispatcher, rules);
        return this;
    }

    /// <summary>Holds no method any more, nor any example.</summary>
    public void Clear()
    {
        methods.Clear();
        examples.Clear();
    }

    public void Forget(string method) => examples.RemoveAll(example => example.Method == method);

    public HeldGrpc Hold(string method, string name, string? request, string? response, string status = "200")
    {
        examples.Add((method, name, request, response, status, CriteriaOf(method, request)));
        return this;
    }

    public string Json() => new JsonObject
    {
        ["service"] = new JsonObject
        {
            ["id"] = "66",
            ["type"] = "GRPC",
            ["operations"] = new JsonArray([.. methods.Select(method => new JsonObject { ["name"] = method.Key, ["dispatcher"] = method.Value.Dispatcher, ["dispatcherRules"] = method.Value.Rules })]),
        },
        ["messagesMap"] = new JsonObject(methods.Keys.Select(name => KeyValuePair.Create<string, JsonNode?>(
            name, new JsonArray([.. examples.Where(example => example.Method == name).Select(example => new JsonObject
            {
                ["type"] = "reqRespPair",
                ["name"] = example.Name,
                ["request"] = new JsonObject { ["name"] = example.Name, ["content"] = example.Request },
                ["response"] = new JsonObject { ["name"] = example.Name, ["content"] = example.Response, ["status"] = example.Status, ["dispatchCriteria"] = example.Criteria },
            })])))),
    }.ToJsonString();

    private string? CriteriaOf(string method, string? request)
    {
        if (methods[method] is not ("QUERY_ARGS", { } rules))
        {
            return null;
        }

        try
        {
            var given = JsonNode.Parse(request!)!.AsObject();
            return given.Any(field => field.Value is JsonArray or JsonObject) ? string.Empty : string.Concat(given
                .Where(field => rules.Split(" && ").Contains(field.Key)).OrderBy(field => field.Key, StringComparer.Ordinal).Select(field => $"?{field.Key}={field.Value?.ToString() ?? "null"}"));
        }
        catch (Exception unreadable) when (unreadable is JsonException or ArgumentNullException or InvalidOperationException)
        {
            return string.Empty;
        }
    }
}
