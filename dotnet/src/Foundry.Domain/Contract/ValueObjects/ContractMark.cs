namespace Foundry.Domain.Contract;

/// <summary>One thing a contract writes that a security rule reads, and where (E1.18).</summary>
public sealed record ContractMark(MarkKind Kind, Location Location);
