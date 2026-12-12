namespace Foundry.Domain.Catalogue;

/// <summary>
/// What became of a pull request no longer listed open, as its forge tells it (FR-301, Q2): closed without a merge, its
/// comparison withdrawn; merged on a date, its comparison kept merged; unknown (the forge cannot tell, or lists it open
/// again), its comparison kept as it is.
/// </summary>
public sealed class PullRequestEnd
{
    private readonly Func<VersionComparison, VersionComparison?> ending;

    private PullRequestEnd(Func<VersionComparison, VersionComparison?> ending)
    {
        this.ending = ending;
    }

    /// <summary>The forge cannot tell: the comparison stays as it is.</summary>
    public static PullRequestEnd Unknown { get; } = new(comparison => comparison);

    /// <summary>Closed without a merge: the comparison is withdrawn.</summary>
    public static PullRequestEnd Closed { get; } = new(_ => null);

    /// <summary>Merged on this date: the comparison is kept, merged on it, until the next version.</summary>
    public static PullRequestEnd MergedOn(DateTimeOffset mergedAt) => new(comparison => comparison.MergedOn(mergedAt));

    /// <summary>What this end makes of the comparison of its pull request; none once withdrawn.</summary>
    internal VersionComparison? Of(VersionComparison comparison) => ending(comparison);
}
