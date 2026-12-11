using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The comparisons of the versions proposed before their merge that the catalogue keeps, first-class collection (FR-301,
/// NFR-03, Q2): the most recent first. A merged comparison is kept only until a more recent comparison of the same API
/// replaces it, the next version.
/// </summary>
public sealed class VersionComparisons : IEnumerable<VersionComparison>
{
    private readonly IReadOnlyList<VersionComparison> comparisons;

    private VersionComparisons(IEnumerable<VersionComparison> comparisons)
    {
        this.comparisons = [.. comparisons
            .OrderByDescending(comparison => comparison.ComparedAt())
            .ThenBy(comparison => comparison.Api().Value, StringComparer.Ordinal)
            .ThenBy(comparison => comparison.PullRequest().Repository.Value, StringComparer.Ordinal)
            .ThenBy(comparison => comparison.PullRequest().Number)];
    }

    /// <summary>Before the first comparison.</summary>
    public static VersionComparisons None { get; } = new([]);

    /// <summary>These comparisons, as a pass kept them.</summary>
    public static VersionComparisons Of(IEnumerable<VersionComparison> comparisons) => new(comparisons);

    /// <summary>The comparisons a pass keeps: each merged one only until a more recent comparison of the same API.</summary>
    public static VersionComparisons KeptOf(IEnumerable<VersionComparison> compared)
    {
        IReadOnlyList<VersionComparison> all = [.. compared];
        return new(all.Where(comparison => !comparison.IsMerged() || !all.Any(comparison.IsFollowedBy)));
    }

    /// <summary>The comparisons of this API, the most recent first.</summary>
    public VersionComparisons Of(ApiName api) => new(comparisons.Where(comparison => comparison.Api() == api));

    /// <summary>The comparisons this pull request proposes, one per API.</summary>
    public VersionComparisons ProposedBy(PullRequestKey pullRequest) => new(comparisons.Where(comparison => comparison.IsProposedBy(pullRequest)));

    /// <summary>The comparisons of the pull requests of this repository.</summary>
    public VersionComparisons On(RepositoryName repository) =>
        new(comparisons.Where(comparison => comparison.PullRequest().Repository == repository));

    public IEnumerator<VersionComparison> GetEnumerator() => comparisons.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
