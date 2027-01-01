namespace Foundry.Domain.Design;

/// <summary>
/// The call of GraphQL an observed exchange holds (E2.3), told by its content alone, never by its path: what the client sent, in the body or,
/// for a <c>GET</c>, in the address, and what the server answered under <c>data</c>.
/// </summary>
public sealed record GraphQlRequest
{
    private const string Success = "200";
    private const string Nothing = "null";

    private readonly JsonMembers data;

    private GraphQlRequest(SentGraphQl sent, JsonMembers data)
    {
        Sent = sent;
        this.data = data;
    }

    public SentGraphQl Sent { get; }

    /// <summary>None for an exchange that is no call of GraphQL, or that was not answered with <c>data</c> alone.</summary>
    public static GraphQlRequest? Of(ObservedCall call)
    {
        if (SentGraphQl.Of(call.Request) is not { } sent || Read(call.Response.Body) is not { } answered
            || call.Status() != Success || answered.Member("errors") is not null)
        {
            return null;
        }

        return new GraphQlRequest(sent, JsonMembers.Of(answered.Member("data") ?? Nothing));
    }

    /// <summary>What was answered under that field of <c>data</c>.</summary>
    internal ExampleValue? Answer(string field) => data.Member(field) is { } json ? new ExampleValue(json) : null;

    /// <summary>The members of a body that is well-formed JSON to its last level; none for any other text.</summary>
    internal static JsonMembers? Read(ObservedBody? body) => body is not null && BodyReader.IsWhole(body.Content) ? JsonMembers.Of(body.Content) : null;
}
