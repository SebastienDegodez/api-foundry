namespace Foundry.Domain.Design;

/// <summary>What a query asks of its answer: its fields as GraphQL writes them (<c>{ id title }</c>, empty for a scalar), and the named fragments they use, the only ones Microcks follows.</summary>
public sealed record GraphQlSelection(string Fields, string Fragments);
