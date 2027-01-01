namespace Foundry.Domain.Design;

/// <summary>The example the first call of a class gives (E2.16), and the query that sent it when it is a call of GraphQL.</summary>
internal sealed record FirstCall(Example Example, GraphQlQuery? Query)
{
    /// <summary>The candidate as its protocol tells it: a call of GraphQL sends its query and its variables, answered under <c>data</c>.</summary>
    internal Example Told(Example candidate) => Query is null ? candidate : Query.Told(candidate);
}
