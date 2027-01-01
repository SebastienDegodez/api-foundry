namespace Foundry.Domain.Design;

/// <summary>The example the first call of a class gives (E2.16), and how it was sent when it is a call of GraphQL.</summary>
internal sealed record FirstCall(Example Example, SentCall? Sent)
{
    /// <summary>The candidate as its protocol tells it: a call of GraphQL sends its query and its variables, answered under <c>data</c>.</summary>
    internal Example Told(Example candidate) => Sent is null ? candidate : Sent.Told(candidate);
}

/// <summary>The query that sent a call of GraphQL, and what its answer holds beside <c>data</c>.</summary>
internal sealed record SentCall(GraphQlQuery Query, Func<Example, Example> Answered)
{
    internal Example Told(Example candidate) => Answered(Query.Told(candidate));
}
