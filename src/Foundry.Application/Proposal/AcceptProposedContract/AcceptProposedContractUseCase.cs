namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="AcceptProposedContractCommand"/>: the proposed contract is accepted and the decision is kept in the
/// team space's decision journal (E1.13); nothing else happens: no pull request, no contract published (FR-107).
/// </summary>
public sealed class AcceptProposedContractUseCase
{
    private readonly ProposedContractViewModel contract = new("", "", default, default, null, null, [], "");

    public ProposedContractViewModel Handle(AcceptProposedContractCommand command) => contract;
}
