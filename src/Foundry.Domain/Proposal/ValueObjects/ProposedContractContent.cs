namespace Foundry.Domain.Proposal;

/// <summary>
/// What a proposed contract holds: the flow it was deduced from and the structure of that flow's traffic, never a value
/// observed in it (FR-107, NFR-02).
/// </summary>
public sealed record ProposedContractContent(ProposedFlow Flow, ContractStructure Structure)
{
    internal ReviewItemKey Item()
    {
        return Flow.Item();
    }
}
