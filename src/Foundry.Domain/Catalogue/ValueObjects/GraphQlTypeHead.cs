namespace Foundry.Domain.Catalogue;

/// <summary>A GraphQL type by its name, and what it is.</summary>
public sealed record GraphQlTypeHead(string Name, GraphQlNature Nature)
{
    public GraphQlTypeHead(string name, GraphQlKind kind)
        : this(name, new GraphQlNature(kind, null))
    {
    }
}
