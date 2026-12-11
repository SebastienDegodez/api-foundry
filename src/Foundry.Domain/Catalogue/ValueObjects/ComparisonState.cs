namespace Foundry.Domain.Catalogue;

/// <summary>
/// When a comparison was made, by the pass that made it, and what became of its pull request (FR-301, NFR-03, Q2): still
/// proposed, or merged on the date the forge gives.
/// </summary>
public sealed record ComparisonState(DateTimeOffset ComparedAt, DateTimeOffset? MergedAt)
{
    /// <summary>A comparison made by the pass of this date, its pull request open.</summary>
    public static ComparisonState ProposedAt(DateTimeOffset comparedAt) => new(comparedAt, null);

    public bool IsMerged() => MergedAt is not null;

    internal ComparisonState MergedOn(DateTimeOffset mergedAt) => this with { MergedAt = mergedAt };
}
