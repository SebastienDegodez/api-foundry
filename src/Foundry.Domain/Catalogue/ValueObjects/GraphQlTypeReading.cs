namespace Foundry.Domain.Catalogue;

/// <summary>A GraphQL type as a person reads it once they chose it: the type, and the lines of its fields.</summary>
public sealed record GraphQlTypeReading(GraphQlType Type, GraphQlRows Rows)
{
    internal static GraphQlTypeReading Of(GraphQlTypes types, GraphQlType type) => new(type, GraphQlRows.Of(types, type.Fields(), type.Name()));
}
