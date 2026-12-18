using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>What a comparison is about (FR-301): the API, and the pull request that proposes a version of it; one comparison per pair.</summary>
public sealed record ComparisonSubject(ApiName Api, ProposingPullRequest PullRequest)
{
    internal PullRequestKey Key() => PullRequest.Key;

    /// <summary>What identifies it: its API and its pull request.</summary>
    internal IEnumerable<string> Fingerprint() => [Api.Value, .. Key().Fingerprint()];

    internal bool IsAt(CommitId commit) => PullRequest.IsAt(commit);

    internal bool IsOn(RepositoryName repository) => PullRequest.IsOn(repository);

    /// <summary>Its order against another subject: by API, then by pull request.</summary>
    internal int CompareWith(ComparisonSubject other)
    {
        var api = string.CompareOrdinal(ApiText(), other.ApiText());
        return api != 0 ? api : PullRequest.CompareWith(other.PullRequest);
    }

    private string ApiText() => Api.Value;

    /// <summary>The same subject, its pull request read at this head.</summary>
    internal ComparisonSubject MovedTo(PullRequestHead head) => this with { PullRequest = PullRequest.MovedTo(head) };
}
