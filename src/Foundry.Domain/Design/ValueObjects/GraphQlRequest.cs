namespace Foundry.Domain.Design;

/// <summary>
/// The call of GraphQL an observed exchange holds (E2.3), told by its content alone, never by its path: what the client sent, in the body or,
/// for a <c>GET</c>, in the address, and what the server answered.
/// </summary>
public sealed record GraphQlRequest
{
    private GraphQlRequest(SentGraphQl sent, AnsweredGraphQl answered)
    {
        Sent = sent;
        Answered = answered;
    }

    public SentGraphQl Sent { get; }

    public AnsweredGraphQl Answered { get; }

    /// <summary>None for an exchange that is no call of GraphQL, or whose answer is none of GraphQL.</summary>
    public static GraphQlRequest? Of(ObservedCall call) =>
        SentGraphQl.Of(call.Request) is { } sent && Read(call.Response.Body) is { } body && AnsweredGraphQl.Of(body, call.Status()) is { } answered
            ? new GraphQlRequest(sent, answered)
            : null;

    /// <summary>The members of a body that is well-formed JSON to its last level; none for any other text.</summary>
    internal static JsonMembers? Read(ObservedBody? body) => body is not null && BodyReader.IsWhole(body.Content) ? JsonMembers.Of(body.Content) : null;
}
