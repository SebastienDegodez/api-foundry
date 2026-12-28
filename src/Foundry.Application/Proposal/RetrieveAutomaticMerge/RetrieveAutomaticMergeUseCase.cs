using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveAutomaticMergeQuery"/>: the proposal is found first, in its team space only, else
/// <see cref="ProposalNotFoundException"/> (P-I4); then whether the team allows automatic merge, read again from its
/// settings, and the merge of its pull request, if Foundry took it (E4.3).
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class RetrieveAutomaticMergeUseCase(IProposalRepository proposals, IAutomaticMergeRepository merges, ITeamAcceptanceRules rules, IUserAuthorization user)
{
    public async Task<AutomaticMergeReviewViewModel> HandleAsync(RetrieveAutomaticMergeQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        _ = await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken) ?? throw new ProposalNotFoundException(query.ProposalId);
        AutomaticMerge? merge = await merges.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken);
        return new AutomaticMergeReviewViewModel((await rules.OfAsync(query.TeamSpaceId, cancellationToken)).AllowsMerge(), merge?.PullRequest(), merge?.Status());
    }
}
