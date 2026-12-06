using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveAutomaticMergeQuery"/>: the proposal is found first, in its team space only, else
/// <see cref="ProposalNotFoundException"/> (P-I4); then whether the team allows automatic merge, read again from its
/// settings, and the merge of its pull request, if Foundry took it (E4.3).
/// </summary>
public sealed class RetrieveAutomaticMergeUseCase(IProposalRepository proposals, IAutomaticMerges merges, ITeamAcceptanceRules rules)
{
    public AutomaticMergeReviewViewModel Handle(RetrieveAutomaticMergeQuery query)
    {
        _ = proposals.Find(query.ProposalId, query.TeamSpaceId) ?? throw new ProposalNotFoundException(query.ProposalId);
        AutomaticMerge? merge = merges.Find(query.ProposalId, query.TeamSpaceId);
        return new AutomaticMergeReviewViewModel(rules.Of(query.TeamSpaceId).AllowsMerge(), merge?.PullRequest(), merge?.Status());
    }
}
