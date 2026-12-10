using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveProposedContractQuery"/>: the proposed contract of that id, of the team space only (§11
/// Isolation), whole (FR-107); one of another team space is refused as an absent one
/// (<see cref="ProposedContractNotFoundException"/>). It changes nothing.
/// </summary>
public sealed class RetrieveProposedContractUseCase(IProposedContractRepository proposedContracts)
{
    public ProposedContractViewModel Handle(RetrieveProposedContractQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var id = new ProposedContractId(query.Id);
        return ProposedContractReading.Whole(proposedContracts.Find(id, query.TeamSpaceId) ?? throw new ProposedContractNotFoundException(id));
    }
}
