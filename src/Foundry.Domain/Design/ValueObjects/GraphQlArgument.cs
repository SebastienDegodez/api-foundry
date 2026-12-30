namespace Foundry.Domain.Design;

/// <summary>An argument of a query or of a mutation.</summary>
public sealed record GraphQlArgument(string Name, GraphQlArgumentType Type);

/// <summary>The type of an argument as the schema writes it (<c>ID!</c>), and whether the mock compares its values, which it does for the scalars of GraphQL alone.</summary>
public sealed record GraphQlArgumentType(string Text, bool Compared)
{
    /// <summary>Whether a query cannot go without it.</summary>
    internal bool IsRequired() => Text.EndsWith('!');
}
