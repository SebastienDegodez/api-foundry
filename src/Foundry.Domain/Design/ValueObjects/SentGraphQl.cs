namespace Foundry.Domain.Design;

/// <summary>What a client sends to call GraphQL: the text of its query, read and never copied, and what goes with it.</summary>
public sealed record SentGraphQl(string Query, SentValues Values)
{
    private const string Read = "GET";
    private const string QueryName = "query";
    private const string VariablesName = "variables";
    private const string OperationName = "operationName";

    /// <summary>None for a request that holds no query.</summary>
    internal static SentGraphQl? Of(ObservedRequest request) => request.Target.Method == Read
        ? InAddress(request.Input.QueryParameters())
        : InBody(GraphQlRequest.Read(request.Input.Body));

    /// <summary>What a body that is well-formed JSON sends; none when it holds no query.</summary>
    public static SentGraphQl? OfBody(string json) => InBody(JsonMembers.Of(json));

    private static SentGraphQl? InBody(JsonMembers? body) => body?.Member(QueryName) is { } query
        ? new SentGraphQl(JsonStrings.Unquoted(query), new SentValues(body.Member(OperationName), JsonMembers.Of(body.Member(VariablesName) ?? string.Empty)))
        : null;

    /// <summary>The same members, each a parameter of the address, the variables as their JSON text.</summary>
    private static SentGraphQl? InAddress(OrderedDictionary<string, ExampleValue> parameters)
    {
        var variables = parameters.GetValueOrDefault(VariablesName) is { Json.Length: > 2 } written ? JsonStrings.Unquoted(written.Json) : "{}";
        return parameters.TryGetValue(QueryName, out var query) && BodyReader.IsWhole(variables)
            ? new SentGraphQl(JsonStrings.Unquoted(query.Json), new SentValues(parameters.GetValueOrDefault(OperationName)?.Json, JsonMembers.Of(variables)))
            : null;
    }
}

/// <summary>The operation a client names among those of its query, and its variables.</summary>
public sealed record SentValues
{
    private readonly JsonMembers variables;

    internal SentValues(string? operation, JsonMembers variables)
    {
        Operation = operation is { Length: > 2 } && operation.StartsWith('"') ? JsonStrings.Unquoted(operation) : null;
        this.variables = variables;
    }

    /// <summary>None when the client names none, or an empty one.</summary>
    public string? Operation { get; }

    /// <summary>The value of a variable; none when the client does not give it.</summary>
    public ExampleValue? Variable(string name) => variables.Member(name) is { } json ? new ExampleValue(json) : null;
}
