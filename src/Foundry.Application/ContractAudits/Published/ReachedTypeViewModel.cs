namespace Foundry.Application.ContractAudits.Published;

/// <summary>A type of a GraphQL schema that changes, by its operation in the changes (<c>TYPE Film</c>), and the operations that lead to it (<c>QUERY film</c>).</summary>
public sealed record ReachedTypeViewModel(string Type, IReadOnlyList<string> Operations);
