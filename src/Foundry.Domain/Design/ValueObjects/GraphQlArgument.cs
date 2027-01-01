namespace Foundry.Domain.Design;

/// <summary>An argument of a query or of a mutation.</summary>
public sealed record GraphQlArgument(string Name, GraphQlArgumentType Type);

/// <summary>What the schema writes of an argument, and whether the mock compares its values, which it does for the scalars of GraphQL alone.</summary>
public sealed record GraphQlArgumentType(DeclaredArgument Declared, bool Compared)
{
    /// <summary>Its type as the schema writes it (<c>ID!</c>).</summary>
    internal string Text() => Declared.Type;

    /// <summary>Whether a query cannot go without it.</summary>
    internal bool IsRequired() => Declared.Type.EndsWith('!');
}

/// <summary>The type of an argument (<c>ID!</c>), and the value it takes when a call does not give it; none when the schema gives none.</summary>
public sealed record DeclaredArgument(string Type, ExampleValue? Default);
