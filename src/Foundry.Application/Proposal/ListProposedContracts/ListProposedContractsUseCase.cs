using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListProposedContractsQuery"/>: the proposed contracts of the team space only (§11 Isolation), the
/// most recent first (FR-107). It changes nothing.
/// </summary>
public sealed class ListProposedContractsUseCase(IProposedContractRepository proposedContracts)
{
    public ProposedContractListViewModel Handle(ListProposedContractsQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return new ProposedContractListViewModel([.. proposedContracts.AllIn(query.TeamSpaceId)
            .Select(ProposedContractReading.Whole)
            .OrderByDescending(contract => contract.ProposedAt)
            .ThenBy(contract => contract.Id, StringComparer.Ordinal)
            .Select(ProposedContractSummary.Of)]);
    }
}
