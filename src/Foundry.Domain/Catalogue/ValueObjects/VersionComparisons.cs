using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The comparisons of the versions proposed before their merge that the catalogue keeps, first-class collection (FR-301,
/// NFR-03, Q2): the most recent first. A merged comparison is kept only until a more recent comparison of the same API
/// replaces it, the next version; then it is <see cref="Replaced"/>, read by the partners (FR-609), by an agent that asks what changed since a version (FR-301)
/// and by the points of the API, which count that its last change was told.
/// </summary>
public sealed class VersionComparisons : IEnumerable<VersionComparison>
{
    /// <summary>How many replaced comparisons are kept of an API: a version that broke is no longer served long before ten others did.</summary>
    private const int MostReplaced = 10;

    private readonly IReadOnlyList<VersionComparison> comparisons;

    private VersionComparisons(IEnumerable<VersionComparison> comparisons, IEnumerable<VersionComparison> replaced)
    {
        this.comparisons = [.. comparisons.Order(VersionComparison.MostRecentFirst)];
        Replaced = [.. replaced.Order(VersionComparison.MostRecentFirst)];
    }

    private VersionComparisons(IEnumerable<VersionComparison> comparisons)
        : this(comparisons, [])
    {
    }

    /// <summary>
    /// The merged comparisons a more recent one replaced, the most recent first, of an API at most ten that break and ten that do not: a
    /// version one breaks may still be served, and a partner reads of it until it is not (<see cref="ToldOf"/>).
    /// </summary>
    public IReadOnlyList<VersionComparison> Replaced { get; }

    /// <summary>Before the first comparison.</summary>
    public static VersionComparisons None { get; } = new([]);

    /// <summary>These comparisons, as a pass kept them.</summary>
    public static VersionComparisons Of(IEnumerable<VersionComparison> comparisons) => new(comparisons);

    /// <summary>The comparisons but those that tell of the APIs of these names, compared or proposed; none of them is named by the others (A5.2).</summary>
    public VersionComparisons Except(IReadOnlySet<ApiName> names) => new(Without(comparisons, names), Without(Replaced, names));

    private static IEnumerable<VersionComparison> Without(IEnumerable<VersionComparison> comparisons, IReadOnlySet<ApiName> names) =>
        comparisons.Where(comparison => !comparison.TellsOfOne(names)).Select(comparison => comparison.Untold(names));

    /// <summary>These comparisons, with these it replaced, as a pass kept them.</summary>
    public VersionComparisons Replacing(IEnumerable<VersionComparison> replaced) =>
        new(comparisons, replaced.Order(VersionComparison.MostRecentFirst)
            .GroupBy(comparison => (comparison.Api(), comparison.Breaks())).SelectMany(alike => alike.Take(MostReplaced)));

    /// <summary>
    /// The comparisons a pass keeps: each merged one only until a more recent comparison of the same API, which replaces it as
    /// others were in <paramref name="previous"/>; one that keeps the version in force replaces no change of version.
    /// </summary>
    public static VersionComparisons KeptOf(IEnumerable<VersionComparison> compared, VersionComparisons previous)
    {
        IReadOnlyList<VersionComparison> all = [.. compared];
        var byReplaced = all.ToLookup(comparison => comparison.IsMerged() && all.Any(comparison.IsFollowedBy));
        return new VersionComparisons(byReplaced[false]).Replacing(byReplaced[true].Concat(previous.Replaced));
    }

    /// <summary>
    /// The comparisons of this API the partners read of on that day, the replaced ones that break included, the most recent
    /// first (FR-609, <see cref="VersionComparison.IsTold"/>).
    /// </summary>
    public VersionComparisons ToldOf(ApiName api, ServiceEndAnnouncements ends, DateOnly today) =>
        new(comparisons.Concat(Replaced.Where(comparison => comparison.Breaks())).Where(comparison => comparison.Api() == api && comparison.IsTold(ends.Until(comparison.Versions().Current), today)));

    /// <summary>The most recent comparison of each API with another version, the one its calendar reads (FR-305).</summary>
    public VersionComparisons Latest() => new(comparisons.Where(comparison => !comparison.KeepsItsVersion()).DistinctBy(comparison => comparison.Api()));

    /// <summary>
    /// Whether a comparison kept of this API breaks a consumer (EP-001-S21, Q2): a version proposed still open, or merged
    /// and kept until the next comparison.
    /// </summary>
    public bool Break(ApiName api) => Of(api).Any(comparison => comparison.Breaks());

    /// <summary>The comparisons of this API, the most recent first.</summary>
    public VersionComparisons Of(ApiName api) => new(comparisons.Where(comparison => comparison.Api() == api));

    /// <summary>The comparisons that tell of this API: its own, and those that brought it as the next version of another gRPC service.</summary>
    public VersionComparisons Telling(ApiName api) => new(comparisons.Where(comparison => comparison.Tells(api)));

    /// <summary>The comparisons of this API, with those a more recent one replaced (FR-301).</summary>
    internal VersionComparisons WithReplacedOf(ApiName api) =>
        new(comparisons.Where(comparison => comparison.Api() == api), Replaced.Where(comparison => comparison.Api() == api));

    /// <summary>The merged comparisons that brought this API as the next version of another one, a gRPC service.</summary>
    internal IEnumerable<VersionComparison> Bringing(ApiName api) => Merged().Where(comparison => comparison.Api() != api && comparison.Tells(api));

    /// <summary>These comparisons, with those that came before them.</summary>
    internal VersionComparisons After(IEnumerable<VersionComparison> former) => new(comparisons.Concat(former), Replaced);

    /// <summary>The comparisons whose pull request was merged, replaced or not, the oldest merge first.</summary>
    internal IEnumerable<VersionComparison> Merged() =>
        comparisons.Concat(Replaced).Where(comparison => comparison.IsMerged()).OrderBy(comparison => comparison.MergedAt()).ThenBy(comparison => comparison.ComparedAt());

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
    /// What these comparisons decide about a version of this API proposed at this head (NFR-03): nothing when it has the
    /// shape and the version in force; the comparison that compared these prints, with its date, read at this head; otherwise
    /// to compare, a comparison then made dated by the pass and replacing it.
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

    /// <summary>
    /// Whether this version of the API is only proposed (FR-405): a pull request proposes it and none of those that proposed
    /// it was merged. One that keeps the version it compares with changes the version in force, it proposes none.
    /// </summary>
    public bool OnlyPropose(ApiIdentity version) =>
        comparisons.Any(comparison => comparison.Replayed() == version && !comparison.KeepsItsVersion()) && !Merge(version);

    /// <summary>Whether a merged pull request proposed this version of the API (FR-405).</summary>
    public bool Merge(ApiIdentity version) => comparisons.Any(comparison => comparison.Replayed() == version && comparison.IsMerged());

    public IEnumerator<VersionComparison> GetEnumerator() => comparisons.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
