using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What a comparison is about (FR-301): the API, and the pull request that proposes a version of it; one comparison per pair.</summary>
public sealed record ComparisonSubject(ApiName Api, ProposingPullRequest PullRequest)
{
    internal PullRequestKey Key() => PullRequest.Key;

    internal bool IsAt(ProposingPullRequest pullRequest) => PullRequest.IsAt(pullRequest);

    /// <summary>The same subject, its pull request read at this head.</summary>
    internal ComparisonSubject MovedTo(PullRequestHead head) => this with { PullRequest = PullRequest.MovedTo(head) };
}
