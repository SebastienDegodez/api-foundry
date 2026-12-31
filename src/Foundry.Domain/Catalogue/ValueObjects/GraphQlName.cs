namespace Foundry.Domain.Catalogue;

/// <summary>A name a GraphQL type stands for: a value of an enumeration, or an object type, and what the schema says of it.</summary>
public sealed record GraphQlName(string Value, GraphQlWords Words)
{
    /// <summary>What a page writes around a value: <c>{"value":"","description":null,"deprecated":false},</c>.</summary>
    private const int Wrapping = 51;

    /// <summary>The characters a page writes of a value of an enumeration.</summary>
    internal long Weight() => Value.Length + (Words.Summary()?.Length ?? 0) + Wrapping;
}
