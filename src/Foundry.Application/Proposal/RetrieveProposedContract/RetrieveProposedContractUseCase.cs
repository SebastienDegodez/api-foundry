using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveProposedContractQuery"/>: the proposed contract of that id, of the team space only (§11
/// Isolation), whole (FR-107); one of another team space is refused as an absent one
/// (<see cref="ProposedContractNotFoundException"/>). It changes nothing.
/// </summary>
public sealed class RetrieveProposedContractUseCase(IProposedContractRepository proposedContracts)
{
    public async Task<ProposedContractViewModel> HandleAsync(RetrieveProposedContractQuery query, CancellationToken cancellationToken)
    {
        var id = new ProposedContractId(query.Id);
        return ProposedContractReading.Whole(await proposedContracts.FindAsync(id, query.TeamSpaceId, cancellationToken) ?? throw new ProposedContractNotFoundException(id));
    }
}
