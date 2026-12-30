namespace Foundry.Domain.Catalogue;

/// <summary>What a GraphQL type is: its kind, and what the schema says of it, none when it says nothing.</summary>
public sealed record GraphQlNature(GraphQlKind Kind, string? Description);
