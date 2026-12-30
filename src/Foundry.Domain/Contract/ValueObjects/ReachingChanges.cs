using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// The classified changes of a contract and, for a GraphQL schema, the types that change, each with the operations that lead to it; no
/// type for another contract.
/// </summary>
public sealed record ReachingChanges(ClassifiedChanges Classified, ValueList<ReachedType> Reached);
