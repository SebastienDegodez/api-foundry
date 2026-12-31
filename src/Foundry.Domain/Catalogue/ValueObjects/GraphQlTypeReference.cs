namespace Foundry.Domain.Catalogue;

/// <summary>The type of an argument or of a field as a GraphQL schema writes it (<c>[Film!]!</c>): its name, whether it is a list, and whether it is never null.</summary>
public sealed record GraphQlTypeReference(string Value)
{
    /// <summary>The signs that wrap a name.</summary>
    private static readonly char[] Wrapping = "[]!".ToCharArray();

    /// <summary>The type without what wraps it (<c>Film</c>).</summary>
    public string Named() => Value.Trim(Wrapping);

    public bool IsList() => Value.StartsWith('[');

    /// <summary>Whether a value is always there: never null.</summary>
    public bool IsRequired() => Value.EndsWith('!');

    /// <summary>The type of one item of the list (<c>Film!</c> of <c>[Film!]!</c>).</summary>
    public GraphQlTypeReference OfItem() => new(Value.TrimEnd('!')[1..^1]);
}
