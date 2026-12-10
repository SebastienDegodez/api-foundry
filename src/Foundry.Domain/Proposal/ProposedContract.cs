namespace Foundry.Domain.Proposal;

/// <summary>
/// Aggregate root: the contract Foundry deduced from the traffic of a flow without a contract, kept for the team space that
/// owns the flow, dated, structure only (FR-107, NFR-02), then accepted or rejected once (E1.13).
/// </summary>
public sealed class ProposedContract;
