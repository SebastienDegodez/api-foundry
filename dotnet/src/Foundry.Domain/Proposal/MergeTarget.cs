namespace Foundry.Domain.Proposal;

internal sealed record MergeTarget(PullRequestLocation PullRequest, DateTimeOffset Since);
