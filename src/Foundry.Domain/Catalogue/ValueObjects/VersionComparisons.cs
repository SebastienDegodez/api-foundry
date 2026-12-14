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
        this.comparisons = [.. comparisons.Order(VersionComparison.MostRecentFirst)];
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
        new(comparisons.Where(comparison => comparison.IsOn(repository)));

    /// <summary>
    /// The comparisons this pull request proposes, kept as they are with their dates while its head did not move and no
    /// shape in force they compared changed (NFR-03): then no file is read; none otherwise, or when it proposes none.
    /// </summary>
    public VersionComparisons? UnchangedFor(PullRequestKey pullRequest, CommitId head, Func<ApiName, OperationsPrint?> inForce)
    {
        var proposed = ProposedBy(pullRequest);
        return proposed.Any() && proposed.All(comparison => comparison.IsUnchanged(head, inForce)) ? proposed : null;
    }

    /// <summary>
    /// The comparison of a version of this API proposed at this head, among these (NFR-03): none when it has the shape and
    /// the version of the version in force; the one that compared these prints, with its date, read at this head; otherwise
    /// a new one, <paramref name="compare"/>, dated by the pass, which replaces it.
    /// </summary>
    public VersionComparison? KeptOrComparedAgain(ApiName api, ComparisonPrint print, PullRequestHead head, Func<VersionComparison> compare)
    {
        var decision = Decide(api, print, head);
        return decision.ToCompare ? compare() : decision.Kept;
    }

    /// <summary>
    /// What these comparisons decide about a version of this API proposed at this head (NFR-03): nothing when it has the
    /// shape and the version in force; the comparison that compared these prints, with its date, read at this head; otherwise
    /// to compare. The rule of <see cref="KeptOrComparedAgain"/>, without making the comparison.
    /// </summary>
    public ComparisonDecision Decide(ApiName api, ComparisonPrint print, PullRequestHead head)
    {
        if (print.ProposesNothing())
        {
            return ComparisonDecision.Nothing;
        }

        return Of(api).FirstOrDefault(comparison => comparison.HasCompared(print))?.MovedTo(head) is { } kept
            ? ComparisonDecision.Standing(kept)
            : ComparisonDecision.Compare;
    }

    /// <summary>The comparisons of this repository while its forge does not answer: kept as they are.</summary>
    public VersionComparisons KeptWhileUnreachable(RepositoryName repository) => On(repository);

    /// <summary>
    /// The comparisons of the pull requests of this repository no longer listed open (Q2), each as its end makes it
    /// (<see cref="PullRequestEnd"/>): withdrawn, merged, or kept as it is; a comparison already merged is kept as it is, its
    /// end not asked again.
    /// </summary>
    public VersionComparisons NoLongerOpenOn(RepositoryName repository, IReadOnlyCollection<PullRequestKey> open, Func<PullRequestKey, PullRequestEnd> endOf) =>
        new(On(repository)
            .Where(comparison => !open.Contains(comparison.PullRequest()))
            .Select(comparison => comparison.EndedBy(endOf))
            .OfType<VersionComparison>());

    public IEnumerator<VersionComparison> GetEnumerator() => comparisons.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
