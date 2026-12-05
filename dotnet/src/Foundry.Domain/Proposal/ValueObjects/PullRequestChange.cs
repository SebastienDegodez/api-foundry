namespace Foundry.Domain.Proposal;

public sealed record PullRequestChange(CommitFiles Commit, PullRequestText Description);
