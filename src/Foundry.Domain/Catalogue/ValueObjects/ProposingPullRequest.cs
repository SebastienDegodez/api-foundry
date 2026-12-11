namespace Foundry.Domain.Catalogue;

/// <summary>The pull request that proposes a version (FR-301): which one it is, and its head as the last pass read it.</summary>
public sealed record ProposingPullRequest(PullRequestKey Key, PullRequestHead Head)
{
    /// <summary>The same pull request, read at this head.</summary>
    internal bool IsAt(string commit) => Head.Commit == commit;

    internal ProposingPullRequest MovedTo(PullRequestHead head) => this with { Head = head };
}
