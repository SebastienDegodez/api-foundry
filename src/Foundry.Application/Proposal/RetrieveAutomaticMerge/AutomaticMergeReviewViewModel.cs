using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model: whether the team space allows automatic merge now, and the automatic merge of a proposal, if Foundry took
/// its pull request: the pull request and where the merge stands (E4.3, §19 Revue zone 1). Port of the Java
/// <c>AutomaticMergeReview</c>.
/// </summary>
public sealed record AutomaticMergeReviewViewModel(bool Allowed, PullRequestLocation? PullRequest, MergeStatus? Status);
