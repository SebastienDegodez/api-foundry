using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListProposedContractsQuery"/>: the proposed contracts of the team space only (§11 Isolation), the
/// most recent first (FR-107). It changes nothing.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListProposedContractsUseCase(IProposedContractRepository proposedContracts, IUserAuthorization user)
{
    public async Task<ProposedContractListViewModel> HandleAsync(ListProposedContractsQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        return new ProposedContractListViewModel([.. (await proposedContracts.AllInAsync(query.TeamSpaceId, cancellationToken))
            .Select(ProposedContractReading.Whole)
            .OrderByDescending(contract => contract.ProposedAt)
            .Select(ProposedContractSummary.Of)]);
    }
}
