namespace Foundry.Domain.ContractScores.Contract;

/// <summary>On which terms an operation is called: how, and with which access while it lasts.</summary>
public sealed record OperationTerms(OperationCall Call, OperationStanding Standing);

/// <summary>What one must know before relying on an operation: the access it asks for, and whether it is deprecated.</summary>
public sealed record OperationStanding(OperationAccess Access, bool Deprecated);

/// <summary>
/// The access an operation asks for: whether the contract tells it, a public operation said to be included, and the rights
/// (scopes) it names, none for an operation OAuth does not protect.
/// </summary>
public sealed record OperationAccess(bool Told, IReadOnlyList<string>? Rights);
