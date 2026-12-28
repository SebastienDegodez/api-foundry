using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreparePullRequestDescriptionQuery"/>: the description of the proposal's pull request in its team
/// space's language, or <see cref="ProposalNotFoundException"/>.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class PreparePullRequestDescriptionUseCase(IProposalRepository proposals, IDeliverySources deliveries, IUserAuthorization user)
{
    public async Task<PullRequestDescription> HandleAsync(PreparePullRequestDescriptionQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        return await deliveries.DescribeAsync(
            await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken)
                ?? throw new ProposalNotFoundException(query.ProposalId),
            query.TeamSpaceId, cancellationToken);
    }
}
