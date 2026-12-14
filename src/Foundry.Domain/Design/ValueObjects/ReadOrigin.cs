namespace Foundry.Domain.Design;

/// <summary>Where a contract was read: the source that gave it and its document.</summary>
public sealed record ReadOrigin(string Source, ContractDocument Document);
