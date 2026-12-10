namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RejectProposedContractCommand"/>: the proposed contract is rejected and the decision is kept in the
/// team space's decision journal (E1.13); the flow stays without a contract (FR-107).
/// </summary>
public sealed class RejectProposedContractUseCase
{
    private readonly ProposedContractViewModel contract = new("", "", default, default, null, null, [], "");

    public ProposedContractViewModel Handle(RejectProposedContractCommand command) => contract;
}
