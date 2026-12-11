namespace Foundry.Domain.Catalogue;

/// <summary>The pull request that proposes a version (FR-301): which one it is, and its head as the last pass read it.</summary>
public sealed record ProposingPullRequest(PullRequestKey Key, PullRequestHead Head)
{
    /// <summary>Whether its head is the head of this one.</summary>
    internal bool IsAt(ProposingPullRequest other) => Head.Commit == other.Head.Commit;

    internal ProposingPullRequest MovedTo(PullRequestHead head) => this with { Head = head };
}
