namespace Foundry.Domain.Catalogue;

/// <summary>A name a GraphQL type stands for: a value of an enumeration, or an object type, and what the schema says of it.</summary>
public sealed record GraphQlName(string Value, GraphQlWords Words);
