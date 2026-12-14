using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListProposedContractsQuery"/>: the proposed contracts of the team space only (§11 Isolation), the
/// most recent first (FR-107). It changes nothing.
/// </summary>
public sealed class ListProposedContractsUseCase(IProposedContractRepository proposedContracts)
{
    public async Task<ProposedContractListViewModel> HandleAsync(ListProposedContractsQuery query, CancellationToken cancellationToken)
    {
        return new ProposedContractListViewModel([.. (await proposedContracts.AllInAsync(query.TeamSpaceId, cancellationToken))
            .Select(ProposedContractReading.Whole)
            .OrderByDescending(contract => contract.ProposedAt)
            .Select(ProposedContractSummary.Of)]);
    }
}
