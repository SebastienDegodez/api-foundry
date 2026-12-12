using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The pull request that proposes a version (FR-301): which one it is, and its head as the last pass read it.</summary>
public sealed record ProposingPullRequest(PullRequestKey Key, PullRequestHead Head)
{
    /// <summary>Whether its head is this commit.</summary>
    internal bool IsAt(CommitId commit) => Head.IsAt(commit);

    internal bool IsOn(RepositoryName repository) => Key.IsOn(repository);

    internal int CompareWith(ProposingPullRequest other) => Key.CompareWith(other.Key);

    internal ProposingPullRequest MovedTo(PullRequestHead head) => this with { Head = head };
}
