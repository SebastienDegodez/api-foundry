namespace Foundry.Domain.Proposal;

/// <summary>The contract file a pull request changes, and how (E1.9, E2.10).</summary>
public sealed record ChangedContract(ContractChange Change, DocumentPath File);
