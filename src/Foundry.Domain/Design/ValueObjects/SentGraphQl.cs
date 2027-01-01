namespace Foundry.Domain.Design;

/// <summary>What a client sends to call GraphQL: the text of its query, read and never copied, and what goes with it.</summary>
public sealed record SentGraphQl(string Query, SentValues Values)
{
    private const string Read = "GET";
    private const string Write = "POST";
    private const string QueryName = "query";
    private const string VariablesName = "variables";
    private const string OperationName = "operationName";
    private const string Extensions = "extensions";

    /// <summary>What a request sends, as its answer helps to tell one of GraphQL, which is a <c>POST</c> or a <c>GET</c>: why it is not read, nothing for a request that is none.</summary>
    internal static CallReading<SentGraphQl> Of(ObservedRequest request, AnswerEvidence answer) => request.Target.Method switch
    {
        Read => InAddress(request.Input.QueryParameters(), answer),
        Write => InBody(request.Input.Body?.Content, answer),
        _ => default(UnreadReason?),
    };

    /// <summary>What a body that is well-formed JSON sends; none when it holds no query.</summary>
    public static SentGraphQl? OfBody(string json) => InBody(JsonMembers.Of(json));

    private static CallReading<SentGraphQl> InBody(string? body, AnswerEvidence answer)
    {
        if (body is null)
        {
            return answer == AnswerEvidence.Other ? default(UnreadReason?) : UnreadReason.NoRequestBody;
        }

        if (!BodyReader.IsWhole(body))
        {
            return Unreadable(answer);
        }

        if (JsonText.Elements(new ExampleValue(body)) is { } queries)
        {
            return queries.Any(IsOfBatch) ? UnreadReason.Batch : default(UnreadReason?);
        }

        var members = JsonMembers.Of(body);
        return members.Member(QueryName) switch
        {
            null => WithoutQuery(name => members.Member(name) is not null, answer),
            ['"', ..] => InBody(members)!,
            _ => Unreadable(answer),
        };
    }

    private static bool IsOfBatch(ExampleValue query)
    {
        var members = JsonMembers.Of(query.Json);
        return members.Member(QueryName) is not null || members.Member(Extensions) is not null;
    }

    private static SentGraphQl? InBody(JsonMembers body) => body.Member(QueryName) is { } query
        ? new SentGraphQl(JsonStrings.Unquoted(query), new SentValues(body.Member(OperationName), JsonMembers.Of(body.Member(VariablesName) ?? string.Empty)))
        : null;

    /// <summary>The same members, each a parameter of the address, the variables as their JSON text.</summary>
    private static CallReading<SentGraphQl> InAddress(OrderedDictionary<string, ExampleValue> parameters, AnswerEvidence answer)
    {
        if (!parameters.TryGetValue(QueryName, out var query))
        {
            return WithoutQuery(parameters.ContainsKey, answer);
        }

        var variables = parameters.GetValueOrDefault(VariablesName) is { Json.Length: > 2 } written ? JsonStrings.Unquoted(written.Json) : "{}";
        return BodyReader.IsWhole(variables)
            ? new SentGraphQl(JsonStrings.Unquoted(query.Json), new SentValues(parameters.GetValueOrDefault(OperationName)?.Json, JsonMembers.Of(variables)))
            : Unreadable(answer);
    }

    /// <summary>What goes with a query, sent without it: the server knows the query by its hash or its name.</summary>
    private static UnreadReason? WithoutQuery(Func<string, bool> has, AnswerEvidence answer) =>
        answer != AnswerEvidence.Other && new[] { OperationName, VariablesName, Extensions }.Any(has) ? UnreadReason.QueryNotSent : null;

    private static UnreadReason? Unreadable(AnswerEvidence answer) => answer == AnswerEvidence.GraphQl ? UnreadReason.UnreadableQuery : null;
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
