namespace Foundry.Domain.Design;

/// <summary>
/// The call of GraphQL an observed exchange holds (E2.3), told by its content alone, never by its path: the text of its query, its
/// variables and what the server answered under <c>data</c>.
/// </summary>
public sealed record GraphQlRequest
{
    private const string Success = "200";
    private const string Nothing = "null";

    private readonly Members members;

    private GraphQlRequest(string query, Members members)
    {
        Query = query;
        this.members = members;
    }

    /// <summary>The text of the query, as the client wrote it: read, never copied.</summary>
    public string Query { get; }

    /// <summary>None for an exchange that is no call of GraphQL, or that was not answered with <c>data</c> alone.</summary>
    public static GraphQlRequest? Of(ObservedCall call)
    {
        if (Read(call.Request.Input.Body) is not { } sent || Read(call.Response.Body) is not { } answered
            || call.Status() != Success || answered.Member("errors") is not null
            || sent.Member("query") is not { } query || !query.StartsWith('"'))
        {
            return null;
        }

        return new GraphQlRequest(JsonStrings.Unquoted(query), new Members(JsonMembers.Of(sent.Member("variables") ?? Nothing), JsonMembers.Of(answered.Member("data") ?? Nothing)));
    }

    /// <summary>The value of a variable; none when the call does not give it.</summary>
    internal ExampleValue? Variable(string name) => members.Variables.Member(name) is { } json ? new ExampleValue(json) : null;

    /// <summary>What was answered under that field of <c>data</c>.</summary>
    internal ExampleValue? Answer(string field) => members.Data.Member(field) is { } json ? new ExampleValue(json) : null;

    /// <summary>The members of a body that is well-formed JSON to its last level; none for any other text.</summary>
    private static JsonMembers? Read(ObservedBody? body) => body is not null && BodyReader.IsWhole(body.Content) ? JsonMembers.Of(body.Content) : null;

    /// <summary>What was sent under <c>variables</c>, and answered under <c>data</c>.</summary>
    private sealed record Members(JsonMembers Variables, JsonMembers Data);
}
