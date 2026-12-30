namespace Foundry.Domain.Catalogue;

/// <summary>What a GraphQL schema names: an argument or a field, by its name, and its type.</summary>
public sealed record GraphQlSlot(string Name, GraphQlTypeReference Type);
