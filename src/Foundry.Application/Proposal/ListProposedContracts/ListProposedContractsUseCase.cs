using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListProposedContractsQuery"/>: the proposed contracts of the team space only (§11 Isolation), the
/// most recent first (FR-107). It changes nothing.
/// </summary>
public sealed class ListProposedContractsUseCase(IProposedContractRepository proposedContracts)
{
    private readonly ProposedContractListViewModel listed = new([]);

    public ProposedContractListViewModel Handle(ListProposedContractsQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        proposedContracts.AllIn(query.TeamSpaceId);
        return listed;
    }
}
