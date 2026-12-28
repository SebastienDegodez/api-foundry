using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveWithdrawalQuery"/> (E4.3): the identifier of the withdrawal proposal when the cancellation
/// committed one, or nothing when the proposal was not yet approved and no withdrawal was made. It changes nothing.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class RetrieveWithdrawalUseCase(IProposalRepository proposals, IUserAuthorization user)
{
    public async Task<ProposalId?> HandleAsync(RetrieveWithdrawalQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        return await proposals.FindAsync(query.WithdrawalId, query.TeamSpaceId, cancellationToken) is null ? null : query.WithdrawalId;
    }
}
