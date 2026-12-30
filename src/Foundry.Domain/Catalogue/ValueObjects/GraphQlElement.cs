using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// What of a GraphQL schema stands for an operation in a comparison, as <c>diff.classifier v1</c> names it: a <c>query</c>, a
/// <c>mutation</c>, a <c>subscription</c> or a <c>type</c> they use, and its name.
/// </summary>
public sealed record GraphQlElement(string Kind, string Name)
{
    /// <summary>The element this key names (<c>QUERY film</c>, <c>TYPE Film</c>); none for the operation of another API.</summary>
    public static GraphQlElement? Of(OperationKey key) => key.Value.Split(' ', 2) switch
    {
        ["QUERY", var name] => new GraphQlElement("query", name),
        ["MUTATION", var name] => new GraphQlElement("mutation", name),
        ["SUBSCRIPTION", var name] => new GraphQlElement("subscription", name),
        ["TYPE", var name] => new GraphQlElement("type", name),
        _ => null,
    };
}
