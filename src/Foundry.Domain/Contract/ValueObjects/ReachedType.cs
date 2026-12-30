using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>A type of a GraphQL schema that changes (<c>TYPE Film</c>), and the operations that lead to it (<c>QUERY film</c>), by name.</summary>
public sealed record ReachedType(string Type, ValueList<string> Operations);
