using System.Text.Json.Nodes;

namespace Foundry.UnitTest.GraphQlMocks;

/// <summary>
/// A GraphQL API as a real Microcks (1.16.0) gives it with <c>?messages=true</c>: each operation with how it chooses its answers, and the examples
/// by the name of their operation alone. An example an operation chooses by its arguments is found by its variables of the same names.
/// </summary>
internal sealed class HeldGraphQl
{
    private readonly Dictionary<string, (string? Dispatcher, string? Rules)> operations = [];
    private readonly List<(string Operation, string Name, string Query, string Variables, string Response, string Status)> examples = [];
    private readonly Dictionary<string, string> required = [];

    public HeldGraphQl(params string[] served)
    {
        Serve(served);
    }

    public void Serve(params string[] served)
    {
        foreach (var operation in served)
        {
            Dispatch(operation, null, null);
        }
    }

    public IReadOnlyList<string> Operations() => [.. operations.Keys];

    public void Dispatch(string operation, string? dispatcher, string? rules) => operations[operation] = (dispatcher, rules);

    public void Forget(string operation) => examples.RemoveAll(example => example.Operation == operation);

    public void Hold(string operation, string name, string query, string variables, string response, string status = "200") =>
        examples.Add((operation, name, query, variables, response, status));

    public void Require(string operation, string header) => required[operation] = header;

    public string Json() => new JsonObject
    {
        ["service"] = new JsonObject
        {
            ["id"] = "66",
            ["type"] = "GRAPHQL",
            ["operations"] = new JsonArray([.. operations.Select(operation => new JsonObject
            {
                ["method"] = operation.Key.Split(' ')[0], ["name"] = operation.Key.Split(' ')[1], ["dispatcher"] = operation.Value.Dispatcher, ["dispatcherRules"] = operation.Value.Rules,
                ["parameterConstraints"] = required.TryGetValue(operation.Key, out var header)
                    ? new JsonArray(new JsonObject { ["name"] = header, ["in"] = "header", ["required"] = true, ["recopy"] = false }) : null,
            })]),
        },
        ["messagesMap"] = new JsonObject(operations.Keys.Select(key => key.Split(' ')[1]).Distinct().Select(name => KeyValuePair.Create<string, JsonNode?>(
            name, new JsonArray([.. examples.Where(example => example.Operation.Split(' ')[1] == name).Select(Pair)])))),
    }.ToJsonString();

    private JsonObject Pair((string Operation, string Name, string Query, string Variables, string Response, string Status) example)
    {
        var content = new JsonObject { ["query"] = example.Query };
        if (example.Variables.Length > 0)
        {
            content["variables"] = JsonNode.Parse(example.Variables);
        }

        return new JsonObject
        {
            ["type"] = "reqRespPair",
            ["name"] = example.Name,
            ["request"] = new JsonObject { ["name"] = example.Name, ["content"] = content.ToJsonString() },
            ["response"] = new JsonObject { ["name"] = example.Name, ["content"] = example.Response, ["status"] = example.Status, ["dispatchCriteria"] = CriteriaOf(example.Operation, content) },
        };
    }

    private string? CriteriaOf(string operation, JsonObject content) => operations[operation] is ("QUERY_ARGS", var rules)
        ? string.Concat((content["variables"]?.AsObject() ?? []).Where(variable => rules!.Split(" && ").Contains(variable.Key)).OrderBy(variable => variable.Key, StringComparer.Ordinal).Select(variable => $"?{variable.Key}={variable.Value}"))
        : null;
}
