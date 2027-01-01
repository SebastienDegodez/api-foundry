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

    /// <summary>Nothing for an exchange that is no call of GraphQL.</summary>
    public static CallReading<GraphQlRequest> Of(ObservedCall call)
    {
        var answer = Read(call.Response.Body);
        var answered = answer is null ? null : AnsweredGraphQl.Of(answer, call.Status());
        return SentGraphQl.Of(call.Request, EvidenceOf(call.Response.Body, answer)).Then<GraphQlRequest>(sent => answered is null ? Unanswered(sent, call.Response.Body) : new GraphQlRequest(sent, answered));
    }

    /// <summary>A search of an API of REST has a <c>query</c> too, which selects nothing.</summary>
    private static UnreadReason? Unanswered(SentGraphQl sent, ObservedBody? body) => sent.Query.Contains('{', StringComparison.Ordinal) ? Unanswered(body?.Content) : null;

    /// <summary>An object too long, too deep or cut short was sent, and is not read.</summary>
    private static UnreadReason Unanswered(string? body) => body is ['{', ..] && !BodyReader.IsWhole(body) ? UnreadReason.TooLarge : UnreadReason.NoResponseBody;

    private static AnswerEvidence EvidenceOf(ObservedBody? body, JsonMembers? answer) => answer switch
    {
        null when body is null => AnswerEvidence.Missing,
        not null when AnsweredGraphQl.Is(answer) => AnswerEvidence.GraphQl,
        _ => AnswerEvidence.Other,
    };

    /// <summary>The members of a body that is well-formed JSON to its last level; none for any other text.</summary>
    internal static JsonMembers? Read(ObservedBody? body) => body is not null && BodyReader.IsWhole(body.Content) ? JsonMembers.Of(body.Content) : null;
}

/// <summary>What an answer tells of its call: that it is one of GraphQL, that it is none, or nothing when it was not sent.</summary>
internal enum AnswerEvidence
{
    Missing,
    GraphQl,
    Other,
}
