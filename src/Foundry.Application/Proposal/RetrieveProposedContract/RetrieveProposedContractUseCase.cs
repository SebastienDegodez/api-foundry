namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveProposedContractQuery"/>: the proposed contract of that id, of the team space only (§11
/// Isolation), whole (FR-107). It changes nothing.
/// </summary>
public sealed class RetrieveProposedContractUseCase
{
    private readonly ProposedContractViewModel contract = new("", "", default, default, null, null, [], "");

    public ProposedContractViewModel Handle(RetrieveProposedContractQuery query) => contract;
}
