using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveProposedContractQuery"/>: the proposed contract of that id, of the team space only (§11
/// Isolation), whole (FR-107); one of another team space is refused as an absent one
/// (<see cref="ProposedContractNotFoundException"/>). It changes nothing.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class RetrieveProposedContractUseCase(IProposedContractRepository proposedContracts, IUserAuthorization user)
{
    public async Task<ProposedContractViewModel> HandleAsync(RetrieveProposedContractQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var id = new ProposedContractId(query.Id);
        return ProposedContractReading.Whole(await proposedContracts.FindAsync(id, query.TeamSpaceId, cancellationToken) ?? throw new ProposedContractNotFoundException(id));
    }
}
